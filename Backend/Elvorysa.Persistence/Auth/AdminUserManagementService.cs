using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Role = Elvorysa.Domain.Identity.UserRole;
using ContractRole = Elvorysa.Contracts.UserRole;

namespace Elvorysa.Persistence.Auth;

public sealed class AdminUserManagementService(ElvorysaDbContext db, IPasswordService passwords, TimeProvider clock) : IAdminUserManagement
{
    private static Role ManagedRole(ContractRole role) => role switch
    {
        ContractRole.Customer => Role.Customer,
        ContractRole.BackofficeUser => Role.BackofficeUser,
        _ => throw new AdminUserManagementException("Unsupported account role.")
    };

    private static AdminUserDto Profile(User u) => new(u.Id, u.FirstName, u.LastName, u.Email, u.Mobile,
        (ContractRole)(int)u.Role, u.IsActive, u.EmailVerified, u.CreatedAt, u.LastLoginAt);

    public async Task<PageResult<AdminUserDto>> ListAsync(ContractRole role, AdminUserSearch search, CancellationToken ct)
    {
        var targetRole = ManagedRole(role);
        var query = db.Users.AsNoTracking().Where(u => !u.IsDeleted && u.Role == targetRole);
        if (search.IsActive is bool active) query = query.Where(u => u.IsActive == active);
        if (!string.IsNullOrWhiteSpace(search.Query))
        {
            var term = search.Query.Trim().ToUpperInvariant();
            query = query.Where(u => u.NormalizedEmail.Contains(term) || u.FirstName.ToUpper().Contains(term)
                || u.LastName.ToUpper().Contains(term) || (u.FirstName + " " + u.LastName).ToUpper().Contains(term)
                || (u.Mobile != null && u.Mobile.Contains(term)));
        }
        var count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id)
            .Skip((search.Page - 1) * search.PageSize).Take(search.PageSize)
            .Select(u => new AdminUserDto(u.Id, u.FirstName, u.LastName, u.Email, u.Mobile, (ContractRole)(int)u.Role,
                u.IsActive, u.EmailVerified, u.CreatedAt, u.LastLoginAt)).ToListAsync(ct);
        return new(rows, count, search.Page, search.PageSize);
    }

    public async Task<AdminUserDto> CreateBackofficeAsync(CreateBackofficeRequest request, Guid actor, string? ip, CancellationToken ct)
    {
        var email = AuthInput.NormalizeEmail(request.Email);
        if (await db.Users.IgnoreQueryFilters().AnyAsync(u => u.NormalizedEmail == email, ct))
            throw new AdminUserManagementException("Email already exists.", 409);
        var user = new User
        {
            FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(),
            Email = request.Email.Trim(), NormalizedEmail = email, Role = Role.BackofficeUser,
            IsActive = true, CreatedAt = clock.GetUtcNow()
        };
        user.PasswordHash = passwords.Hash(user, request.Password);
        db.Users.Add(user);
        Audit(actor, user.Id, "BackofficeUserCreated", ip);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_users_normalized_email" })
        { throw new AdminUserManagementException("Email already exists.", 409); }
        return Profile(user);
    }

    public async Task SetStatusAsync(Guid id, ContractRole role, bool active, Guid actor, string? ip, CancellationToken ct)
    {
        var targetRole = ManagedRole(role);
        if (id == actor) throw new AdminUserManagementException("You cannot change your own account status.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {id} FOR UPDATE")
            .IgnoreQueryFilters().SingleOrDefaultAsync(ct);
        if (user is null || user.IsDeleted || user.Role != targetRole)
            throw new AdminUserManagementException("Account not found.", 404);
        if (user.IsActive == active) { await tx.CommitAsync(ct); return; }
        var now = clock.GetUtcNow();
        user.IsActive = active;
        user.UpdatedAt = now;
        if (!active)
        {
            await db.RefreshTokens.Where(t => t.UserId == id && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTimeOffset?)now)
                    .SetProperty(t => t.UpdatedAt, (DateTimeOffset?)now).SetProperty(t => t.RevokedIp, ip), ct);
            await db.PasswordResetTokens.Where(t => t.UserId == id && t.UsedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTimeOffset?)now)
                    .SetProperty(t => t.UpdatedAt, (DateTimeOffset?)now), ct);
        }
        Audit(actor, id, active ? "ManagedUserActivated" : "ManagedUserDeactivated", ip);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<PageResult<AdminActivityLogDto>> ActivityAsync(ActivityLogSearch search, CancellationToken ct)
    {
        var logs = db.UserActivityLogs.AsNoTracking();
        if (search.UserId is Guid id) logs = logs.Where(l => l.UserId == id);
        if (!string.IsNullOrWhiteSpace(search.Query))
        {
            var term = search.Query.Trim().ToUpperInvariant();
            logs = logs.Where(l => l.Action.ToUpper().Contains(term) || l.EntityName.ToUpper().Contains(term));
        }
        var count = await logs.CountAsync(ct);
        var rows = await logs.OrderByDescending(l => l.CreatedAt).ThenBy(l => l.Id)
            .Skip((search.Page - 1) * search.PageSize).Take(search.PageSize)
            .Select(l => new AdminActivityLogDto(l.Id, l.CreatedAt, l.UserId,
                db.Users.Where(u => u.Id == l.UserId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefault(),
                l.Action, l.EntityName, l.EntityId)).ToListAsync(ct);
        return new(rows, count, search.Page, search.PageSize);
    }

    private void Audit(Guid actor, Guid target, string action, string? ip) => db.UserActivityLogs.Add(new UserActivityLog
    {
        UserId = actor, EntityId = target, EntityName = "User", Action = action,
        IpAddress = ip, CreatedAt = clock.GetUtcNow()
    });
}
