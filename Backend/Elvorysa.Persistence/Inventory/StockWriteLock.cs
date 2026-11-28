using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence.Inventory;

// All catalog, inventory and future order stock writers acquire this lock
// FIRST, before any relevant reads, in the same PostgreSQL transaction.
// A global lock intentionally favors correctness for this single-seller store.
public static class StockWriteLock
{
    public static Task AcquireAsync(ElvorysaDbContext db, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Stock write requires an existing database transaction.");
        return db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(721948563)", ct);
    }
}
