using Elvorysa.Application.Auth;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Api.Auth;

public static class AdminBootstrap
{
    // Explicit local/ops CLI mode only. Never exposes a public setup endpoint.
    public static async Task RunAsync(IServiceProvider services, IConfiguration config, CancellationToken ct = default)
    {
        var email = config["BootstrapAdmin:Email"];
        var password = config["BootstrapAdmin:Password"];
        if (!AuthInput.ValidEmail(email) || !AuthInput.ValidPassword(password))
            throw new InvalidOperationException("Configure BootstrapAdmin:Email and a 12-128 character BootstrapAdmin:Password.");
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ElvorysaDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(721948562)", ct);
        if (await db.Users.IgnoreQueryFilters().AnyAsync(x => x.Role == UserRole.Admin, ct))
            throw new InvalidOperationException("An administrator already exists. Bootstrap refused.");
        var normalized = AuthInput.NormalizeEmail(email!);
        if (await db.Users.IgnoreQueryFilters().AnyAsync(x => x.NormalizedEmail == normalized, ct))
            throw new InvalidOperationException("This email already exists. Bootstrap refused.");
        var user = new User { FirstName = "Store", LastName = "Administrator", Email = email!.Trim(), NormalizedEmail = normalized, Role = UserRole.Admin, IsActive = true };
        user.PasswordHash = hasher.Hash(user, password!);
        db.Users.Add(user);
        db.UserActivityLogs.Add(new UserActivityLog { UserId = user.Id, EntityId = user.Id, EntityName = "User", Action = "AdminBootstrapped" });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        Console.WriteLine("Initial administrator created. Remove bootstrap credentials from configuration.");
    }
}
