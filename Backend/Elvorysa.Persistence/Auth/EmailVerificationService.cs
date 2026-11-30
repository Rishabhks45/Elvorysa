using System.Security.Cryptography;
using System.Text;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Catalog;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Auth;

public sealed class EmailVerificationService(ElvorysaDbContext db,IEmailVerificationSender sender,TimeProvider clock):IEmailVerificationService
{
    private Task<User?> Lock(Guid id,CancellationToken ct)=>db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {id} FOR UPDATE").IgnoreQueryFilters().SingleOrDefaultAsync(ct);
    private static bool Eligible(User? u,DateTimeOffset now)=>u is {IsActive:true,IsDeleted:false,TwoFactorEnabled:false,Role:UserRole.Customer}&&(u.LockoutEnd==null||u.LockoutEnd<=now);
    private static string Hash(User u,string code)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(u.Id.ToString("N")+":"+u.NormalizedEmail+":"+code)));
    public async Task<bool> Send(Guid userId,CancellationToken ct)
    {
        if(!sender.IsConfigured)throw new CatalogException("Email verification delivery is not configured.",503);
        string code,email;
        await using(var tx=await db.Database.BeginTransactionAsync(ct))
        {
            var now=clock.GetUtcNow();var u=await Lock(userId,ct);
            if(!Eligible(u,now)||u is null)throw new CatalogException("Account is unavailable.",403);
            if(u.EmailVerified)return true;
            if(u.EmailVerificationSentAt>now.AddMinutes(-1))throw new CatalogException("Wait one minute before requesting another code.",429);
            code=Convert.ToHexString(RandomNumberGenerator.GetBytes(16));email=u.Email;
            u.EmailVerificationHash=Hash(u,code);u.EmailVerificationSentAt=now;u.EmailVerificationExpiresAt=now.AddMinutes(30);
            db.UserActivityLogs.Add(new UserActivityLog{UserId=u.Id,EntityName="User",EntityId=u.Id,Action="EmailVerificationRequested",CreatedAt=now});
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        }
        try{await sender.SendAsync(email,code,ct);}
        catch(Exception) when(!ct.IsCancellationRequested){throw new CatalogException("Verification email could not be sent. Retry after one minute.",503);}
        return true;
    }
    public async Task<bool> Confirm(Guid userId,string code,CancellationToken ct)
    {
        code=code?.Trim().ToUpperInvariant()??"";
        if(code.Length!=32||!code.All(char.IsAsciiHexDigit))throw new CatalogException("Invalid or expired verification code.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var now=clock.GetUtcNow();var u=await Lock(userId,ct);
        if(!Eligible(u,now)||u is null||u.EmailVerified||u.EmailVerificationHash is not {Length:64}||u.EmailVerificationExpiresAt is null||u.EmailVerificationExpiresAt<=now||
            !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(u.EmailVerificationHash),Encoding.ASCII.GetBytes(Hash(u,code))))
            throw new CatalogException("Invalid or expired verification code.");
        u.EmailVerified=true;u.EmailVerificationHash=null;u.EmailVerificationExpiresAt=null;u.UpdatedAt=now;
        // JWT claim changes are checked against DB; require a fresh login for all existing sessions.
        await db.RefreshTokens.Where(t=>t.UserId==u.Id&&t.RevokedAt==null).ExecuteUpdateAsync(s=>s.SetProperty(t=>t.RevokedAt,(DateTimeOffset?)now).SetProperty(t=>t.UpdatedAt,(DateTimeOffset?)now),ct);
        db.UserActivityLogs.Add(new UserActivityLog{UserId=u.Id,EntityName="User",EntityId=u.Id,Action="EmailVerified",CreatedAt=now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return true;
    }
}
