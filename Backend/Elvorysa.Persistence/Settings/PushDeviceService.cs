using Elvorysa.Application.Catalog;
using Elvorysa.Application.Settings;
using Elvorysa.Contracts;
using Elvorysa.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Role=Elvorysa.Domain.Identity.UserRole;
namespace Elvorysa.Persistence.Settings;
public sealed class PushDeviceService(ElvorysaDbContext db,TimeProvider clock):IPushDevices
{
    public async Task<PushDevicePreference> Register(Guid actor,Guid session,RegisterPushDeviceRequest input,CancellationToken ct)
    {
        if(input.InstallationId==Guid.Empty||input.Platform is not ("Android" or "iOS")||
            string.IsNullOrWhiteSpace(input.Token)||input.Token.Length>2048||input.Token.Any(c=>char.IsWhiteSpace(c)||char.IsControl(c)))
            throw new CatalogException("Invalid device registration.",400);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        // Serialize registration across devices and with refresh/logout for this user.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(184628214, 4201)",ct);
        var user=await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id={actor} FOR UPDATE").IgnoreQueryFilters().SingleOrDefaultAsync(ct);
        var now=clock.GetUtcNow();
        if(user is null||user.IsDeleted||!user.IsActive||user.Role!=Role.Customer||
            !await db.RefreshTokens.AnyAsync(x=>x.Id==session&&x.UserId==actor&&x.RevokedAt==null&&x.ExpiresAt>now,ct))
            throw new CatalogException("Session invalid.",401);
        await db.PushDevices.Where(x=>x.UserId==actor&&!db.RefreshTokens.Any(t=>t.Id==x.SessionId&&t.UserId==actor&&t.RevokedAt==null&&t.ExpiresAt>now)).ExecuteDeleteAsync(ct);
        var row=await db.PushDevices.SingleOrDefaultAsync(x=>x.Id==input.InstallationId,ct);
        if((row is null||row.UserId!=actor)&&await db.PushDevices.CountAsync(x=>x.UserId==actor,ct)>=10)
            throw new CatalogException("Maximum registered devices reached.",409);
        await db.PushDevices.Where(x=>x.Token==input.Token&&x.Id!=input.InstallationId).ExecuteDeleteAsync(ct);
        if(row is null)
        {
            row=new PushDevice{Id=input.InstallationId};
            db.PushDevices.Add(row);
        }
        if(row.UserId!=actor||row.SessionId!=session||row.Token!=input.Token||row.Platform!=input.Platform)
        {
            row.Generation=Guid.NewGuid();row.RegisteredAt=now;
        }
        row.UserId=actor;row.SessionId=session;row.Token=input.Token;row.Platform=input.Platform;row.LastSeenAt=now;
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new(true);
    }
    public async Task<PushDevicePreference> Remove(Guid actor,Guid session,Guid installation,CancellationToken ct)
    {
        await db.PushDevices.Where(x=>x.Id==installation&&x.UserId==actor&&x.SessionId==session).ExecuteDeleteAsync(ct);
        return new(false);
    }
}
