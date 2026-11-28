using Elvorysa.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace Elvorysa.IntegrationTests;

public sealed class DatabaseModelTests
{
    private static ElvorysaDbContext CreateContext() => new(new DbContextOptionsBuilder<ElvorysaDbContext>()
        .UseNpgsql("Host=localhost;Database=elvorysa_model_only;Username=postgres")
        .UseSnakeCaseNamingConvention().Options);

    [Fact]
    public void ModelMapsAllBusinessTables()
    {
        using var db = CreateContext();
        var names = db.Model.GetEntityTypes().Select(e => e.GetTableName()).Distinct().ToArray();
        Assert.Equal(65, names.Length);
        Assert.Contains("payment_webhook_events", names);
        Assert.Contains("payment_gateway_configurations", names);
        Assert.Contains("inventory", names);
        Assert.Contains("users", names);
        Assert.Contains("gift_card_transactions", names);
    }

    [Fact]
    public void InitialMigrationCanGenerateSqlWithoutDatabaseConnection()
    {
        using var db = CreateContext();
        Assert.Contains("20261128000100_InitialSchema", db.Database.GetMigrations());
        var sql = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE \"users\"", sql);
        Assert.Contains("CREATE VIEW \"vw_inventory_status\"", sql);
        Assert.Contains("GENERATED ALWAYS AS", sql);
        Assert.Contains("CREATE TABLE payment_gateway_configurations", sql);
        Assert.Contains("CREATE TABLE payment_webhook_events", sql);
    }

    [Fact]
    public void RuntimeModelMatchesFrozenMigrationSnapshot()
    {
        using var db = CreateContext();
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
