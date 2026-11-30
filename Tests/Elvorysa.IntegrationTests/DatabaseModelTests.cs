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
        Assert.Equal(70, names.Length);
        Assert.Contains("push_devices", names);
        Assert.Contains("push_deliveries", names);
        Assert.Contains("gst_credit_notes", names);
        Assert.Contains("email_outbox", names);
        Assert.Contains("loyalty_point_lots", names);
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
        Assert.Contains("20261201000100_AddPushDevices", db.Database.GetMigrations());
        Assert.Contains("CREATE TABLE push_devices", sql);
        Assert.Contains("CREATE TABLE push_deliveries", sql);
        Assert.Contains("ux_push_deliveries_event_device_generation", sql);
    }

    [Fact]
    public void RuntimeModelMatchesFrozenMigrationSnapshot()
    {
        using var db = CreateContext();
        var snapshot=db.GetService<IMigrationsAssembly>().ModelSnapshot!.Model;
        var old=db.GetService<IModelRuntimeInitializer>().Initialize(snapshot,designTime:true);
        var current=db.GetService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model;
        var differences=db.GetService<IMigrationsModelDiffer>().GetDifferences(old.GetRelationalModel(),current.GetRelationalModel());
        var detail=string.Join("\n",differences.Select(d=>d.GetType().Name+": "+string.Join(", ",d.GetType().GetProperties().Where(p=>p.PropertyType.IsPrimitive||p.PropertyType==typeof(string)||p.PropertyType==typeof(Type)||p.PropertyType==typeof(bool?)||p.PropertyType==typeof(int?)).Select(p=>p.Name+"="+p.GetValue(d)))));
        Assert.False(db.Database.HasPendingModelChanges(),detail);
    }
}
