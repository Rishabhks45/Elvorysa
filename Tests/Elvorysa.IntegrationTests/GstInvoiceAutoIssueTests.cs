using System.Text.Json;
using Elvorysa.Application.Finance;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Fulfillment;
using Elvorysa.Domain.Identity;
using Elvorysa.Domain.Orders;
using Elvorysa.Persistence;
using Elvorysa.Persistence.Finance;
using Elvorysa.Persistence.Catalog;
using Elvorysa.Persistence.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace Elvorysa.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class GstInvoiceAutoIssueTests
{
    private sealed class PdfFixture : IGstInvoicePdfRenderer
    {
        public int Renders { get; private set; }
        public byte[] Render(GstInvoiceDocument doc) { Renders++; return [1]; }
    }

    [Fact]
    public async Task AutomaticIssuanceIsOptInLiveOnlyAndIdempotent()
    {
        var connection = Environment.GetEnvironmentVariable("ELVORYSA_TEST_DB_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection)) return;
        Assert.Equal("elvorysa_ci_test", new NpgsqlConnectionStringBuilder(connection).Database);
        await using var db = new ElvorysaDbContext(new DbContextOptionsBuilder<ElvorysaDbContext>()
            .UseNpgsql(connection).UseSnakeCaseNamingConvention().Options);
        var ct = CancellationToken.None;
        await db.Database.MigrateAsync(ct);

        var now = DateTimeOffset.UtcNow;
        var user = new User { FirstName="QA", LastName="Buyer", Email=$"{Guid.NewGuid():N}@example.invalid", PasswordHash="fixture" };
        user.NormalizedEmail = user.Email.ToUpperInvariant();
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var catalog = new CatalogManagementService(db,TimeProvider.System);
        var tax = await new StoreConfiguration(db,TimeProvider.System).SaveTax(null,new TaxRateInput("QA auto "+suffix,10),user.Id,ct);
        var category = await catalog.SaveCategoryAsync(null,new CategoryInput("QA auto "+suffix,"qa-auto-"+suffix),user.Id,ct);
        var brand = await catalog.SaveBrandAsync(null,new BrandInput("QA auto "+suffix,"qa-auto-"+suffix),user.Id,ct);
        var product = await catalog.SaveProductAsync(null,new ProductInput("QA fixture", "qa-auto-"+suffix, brand,"Fixture item",category,[category],[],
            [new VariantInput(null,"QA-AUTO-"+suffix,120,100,50,[])],[],CatalogProductStatus.Active,TaxRateId:tax.Id),user.Id,true,ct);
        var variantId = await db.ProductVariants.Where(x=>x.ProductId==product).Select(x=>x.Id).SingleAsync(ct);

        Guid Seed(PaymentGatewayMode mode, DateTimeOffset paidAt, bool captured=true)
        {
            var order = new Order
            {
                UserId=user.Id, OrderNumber=$"AUTO-{Guid.NewGuid():N}", OrderStatus="Confirmed", PaymentStatus="Paid",
                Subtotal=100, Tax=10, GrandTotal=110, CreatedAt=paidAt, PlacedAt=paidAt,
                GstSellerSnapshot=JsonSerializer.Serialize(new GstInvoiceSeller("QA Seller","QA Store","07ZZZZZ9999Z9Z2","Fixture Road","New Delhi","07","110001","QA"))
            };
            db.Orders.Add(order);
            db.OrderItems.Add(new OrderItem { OrderId=order.Id, ProductVariantId=variantId, ProductName="Fixture product", BrandName="Fixture",
                Sku="QA-AUTO", HsnSnapshot="33049990", Quantity=1, UnitPrice=100, TaxRate=10, TaxAmount=10, Total=110 });
            db.OrderAddresses.Add(new OrderAddress { OrderId=order.Id, Type="Shipping", FullName="QA Buyer",
                AddressLine1="Fixture Street", City="New Delhi", State="Delhi", PostalCode="110001", Mobile="0000000000", Country="IN" });
            var payment = new Payment { OrderId=order.Id, Method="Card", Gateway="Razorpay", Amount=110,
                Status="Paid", TransactionId=$"qa-pay-{order.Id:N}", GatewayOrderId=$"qa-order-{order.Id:N}", PaidAt=paidAt, Currency="INR" };
            db.Payments.Add(payment);
            db.PaymentTransactions.Add(new PaymentTransaction { PaymentId=payment.Id, Type="RazorpayCreateIntent",
                Status="Created", GatewayReference=payment.GatewayOrderId, Amount=110,
                ResponseJson=JsonSerializer.Serialize(new { Mode=mode }) });
            if (captured)
                db.PaymentTransactions.Add(new PaymentTransaction { PaymentId=payment.Id, Type="RazorpayCaptured",
                    Status="Paid", GatewayReference=payment.TransactionId, Amount=110 });
            return order.Id;
        }

        var eligible = Seed(PaymentGatewayMode.Live, now);
        var test = Seed(PaymentGatewayMode.Test, now);
        var historical = Seed(PaymentGatewayMode.Live, now.AddDays(-1));
        var withoutCapture = Seed(PaymentGatewayMode.Live, now, captured:false);
        await db.SaveChangesAsync(ct);
        var pdf = new PdfFixture();
        var settings = new GstInvoiceOptions { Enabled=true };
        var service = new GstInvoiceService(db, Options.Create(settings), pdf, TimeProvider.System);

        Assert.Empty(await service.FindAutoIssueCandidates(0,25,ct));
        Assert.Equal(503,(await Assert.ThrowsAsync<GatewayConfigurationException>(()=>service.AutoIssue(eligible,ct))).Status);
        settings.AutoIssueFromUtc = now.AddMinutes(-1);
        var candidates = await service.FindAutoIssueCandidates(0,100,ct);
        Assert.Contains(eligible,candidates);
        Assert.DoesNotContain(test,candidates);
        Assert.DoesNotContain(historical,candidates);
        Assert.Contains("predates", (await Assert.ThrowsAsync<GatewayConfigurationException>(()=>service.AutoIssue(historical,ct))).Message);
        Assert.Contains("Test orders", (await Assert.ThrowsAsync<GatewayConfigurationException>(()=>service.AutoIssue(test,ct))).Message);
        Assert.Contains("capture record", (await Assert.ThrowsAsync<GatewayConfigurationException>(()=>service.AutoIssue(withoutCapture,ct))).Message);

        var first = await service.AutoIssue(eligible,ct);
        var repeated = await service.AutoIssue(eligible,ct);
        Assert.Equal(first.Number,repeated.Number);
        Assert.Equal(110m,(await service.Get(eligible,user.Id,ct)).Data.Total);
        Assert.Equal(1,pdf.Renders);
        Assert.Single(await db.Invoices.Where(x=>x.OrderId==eligible).ToListAsync(ct));
        Assert.DoesNotContain(eligible,await service.FindAutoIssueCandidates(0,100,ct));
        Assert.True(await db.UserActivityLogs.AnyAsync(x=>x.EntityId==first.Id && x.UserId==null && x.Action=="GstInvoiceAutoIssued",ct));
    }
}
