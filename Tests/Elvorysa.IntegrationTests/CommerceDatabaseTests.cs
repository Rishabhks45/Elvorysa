using System.Security.Cryptography;
using System.Text;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Fulfillment;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence;
using Elvorysa.Persistence.Catalog;
using Elvorysa.Persistence.Inventory;
using Elvorysa.Persistence.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;
using Role=Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class CommerceDatabaseTests
{
    private sealed class FixtureResetMailbox : IPasswordResetSender
    {
        public bool IsConfigured => true;
        public List<(string Email, string Token)> Messages { get; } = [];
        public Task SendAsync(string email, string token, CancellationToken ct)
        {
            Messages.Add((email, token));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task ShippingQueueFiltersBeforePaginationAndCountsOnlyEligibleOrders()
    {
        var connection = Environment.GetEnvironmentVariable("ELVORYSA_TEST_DB_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            return;
        Assert.Equal("elvorysa_ci_test", new NpgsqlConnectionStringBuilder(connection).Database);
        await using var db = new ElvorysaDbContext(new DbContextOptionsBuilder<ElvorysaDbContext>()
            .UseNpgsql(connection).UseSnakeCaseNamingConvention().Options);
        var ct = CancellationToken.None;
        await db.Database.MigrateAsync(ct);
        var fulfillment = new FulfillmentService(db, null!, TimeProvider.System);
        var previous = await fulfillment.Orders(1, ct, shippingOnly: true);
        var stamp = DateTimeOffset.UtcNow.AddDays(1);
        Elvorysa.Domain.Orders.Order Create(string status, DateTimeOffset time) =>
            new() { OrderNumber = "QUEUE-" + Guid.NewGuid().ToString("N"), OrderStatus = status, PaymentStatus = "Paid", CreatedAt = time };

        var packed = Create("Packed", stamp);
        var newer = Enumerable.Range(1, 25).Select(i => Create("Confirmed", stamp.AddMinutes(i))).ToArray();
        db.Orders.Add(packed);
        db.Orders.AddRange(newer);
        await db.SaveChangesAsync(ct);

        var shipping = await fulfillment.Orders(1, ct, shippingOnly: true);
        Assert.Equal(previous.TotalCount + 1, shipping.TotalCount);
        Assert.Equal(packed.Id, shipping.Items[0].Id);
        var unfiltered = await fulfillment.Orders(1, ct);
        Assert.DoesNotContain(unfiltered.Items, order => order.Id == packed.Id);
        Assert.Equal(0, (await fulfillment.Orders(1, ct, newer[0].Id, shippingOnly: true)).TotalCount);
        Assert.Equal(packed.Id, Assert.Single((await fulfillment.Orders(1, ct, packed.Id, shippingOnly: true)).Items).Id);
    }

    [Fact]
    public async Task OrderHistoryGroupsFilterBeforePagination()
    {
        var cs=Environment.GetEnvironmentVariable("ELVORYSA_TEST_DB_CONNECTION");
        if(string.IsNullOrWhiteSpace(cs))return;
        Assert.Equal("elvorysa_ci_test",new NpgsqlConnectionStringBuilder(cs).Database);
        await using var db=new ElvorysaDbContext(new DbContextOptionsBuilder<ElvorysaDbContext>().UseNpgsql(cs).UseSnakeCaseNamingConvention().Options);
        var ct=CancellationToken.None;
        await db.Database.MigrateAsync(ct);
        var a=new User{FirstName="Test",LastName="A",Email=$"{Guid.NewGuid():N}@example.invalid",PasswordHash="test",Role=Role.Customer};
        var b=new User{FirstName="Test",LastName="B",Email=$"{Guid.NewGuid():N}@example.invalid",PasswordHash="test",Role=Role.Customer};
        a.NormalizedEmail=a.Email.ToUpperInvariant();b.NormalizedEmail=b.Email.ToUpperInvariant();
        db.Users.AddRange(a,b);
        void Add(Guid owner,string status,int minutes)
        {
            db.Orders.Add(new Elvorysa.Domain.Orders.Order{UserId=owner,OrderStatus=status,OrderNumber=$"TEST-{Guid.NewGuid():N}",CreatedAt=DateTimeOffset.UtcNow.AddMinutes(minutes)});
        }
        Add(a.Id,"Confirmed",-25);Add(a.Id,"Shipped",-24);Add(a.Id,"Cancelled",-1);Add(a.Id,"PartiallyReturned",0);
        for(var i=1;i<=25;i++)Add(a.Id,"Delivered",i);
        Add(b.Id,"Confirmed",26);
        await db.SaveChangesAsync(ct);
        var service=new CheckoutService(db,null!,null!,null!,TimeProvider.System,null!);
        var active=await service.List(a.Id,1,ct,"active");
        Assert.Equal(2,active.TotalCount);
        Assert.Equal(new[]{"Shipped","Confirmed"},active.Items.Select(o=>o.OrderStatus));
        var done=await service.List(a.Id,2,ct,"completed");
        Assert.Equal(26,done.TotalCount);
        Assert.Equal(new[]{"Delivered","PartiallyReturned"},done.Items.Select(o=>o.OrderStatus));
        Assert.Equal("Cancelled",Assert.Single((await service.List(a.Id,1,ct,"cancelled")).Items).OrderStatus);
        Assert.Equal(29,(await service.List(a.Id,1,ct)).TotalCount);
    }

    private sealed class FixtureEmailTransport:Elvorysa.Persistence.Settings.IEmailNotificationTransport
    {
        public List<(string Recipient,string Subject,string Body,int Attachments)> Mail {get;}=[];
        public Task SendAsync(Elvorysa.Application.Settings.EmailNotificationOptions config,System.Net.Mail.MailMessage mail,CancellationToken ct)
        {
            Mail.Add((mail.To.Single().Address,mail.Subject,mail.Body,mail.Attachments.Count));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task TemplateTestEmailOnlyGoesToVerifiedAdminWithSampleData()
    {
        var cs=Environment.GetEnvironmentVariable("ELVORYSA_TEST_DB_CONNECTION");
        if(string.IsNullOrWhiteSpace(cs))return;
        Assert.Equal("elvorysa_ci_test",new NpgsqlConnectionStringBuilder(cs).Database);
        await using var db=new ElvorysaDbContext(new DbContextOptionsBuilder<ElvorysaDbContext>().UseNpgsql(cs).UseSnakeCaseNamingConvention().Options);
        var ct=CancellationToken.None;
        await db.Database.MigrateAsync(ct);
        var a=new User{FirstName="Test",LastName="Admin",Email=$"{Guid.NewGuid():N}@example.invalid",PasswordHash="test",Role=Role.Admin,EmailVerified=true};
        a.NormalizedEmail=a.Email.ToUpperInvariant();
        db.Users.Add(a);
        await db.SaveChangesAsync(ct);
        var transport=new FixtureEmailTransport();
        var options=Options.Create(new Elvorysa.Application.Settings.EmailNotificationOptions{
            Enabled=true,Host="smtp.example.invalid",Username="fixture",Password="fixture",From="store@example.invalid",
            StoreOrigin="https://example.invalid",DeliverEventsAfterUtc=DateTimeOffset.UtcNow});
        var sut=new Elvorysa.Persistence.Settings.EmailNotificationService(db,options,TimeProvider.System,null!,transport);
        var draft=new EmailTemplateTestInput("INVOICE_ISSUED","Invoice {{InvoiceNumber}}","Hello {{FirstName}}, {{Link}}");
        Assert.True(await sut.SendTest(a.Id,draft,ct));
        var message=Assert.Single(transport.Mail);
        Assert.Equal(a.Email,message.Recipient);
        Assert.Equal("[TEST] Invoice TEST-INV-1001",message.Subject);
        Assert.Contains("Sample Customer",message.Body);
        Assert.Equal(0,message.Attachments);
        await Assert.ThrowsAsync<Elvorysa.Application.Catalog.CatalogException>(()=>sut.SendTest(Guid.NewGuid(),draft,ct));
        Assert.Single(transport.Mail);
    }

    // Test-only provider double. Never sends an HTTP payment or refund request.
    private sealed class TestCredentials:IRazorpayCredentialReader
    {
        public Task<RazorpayCredentials> ReadAsync(PaymentGatewayMode mode,CancellationToken ct)=>Task.FromResult(new RazorpayCredentials("rzp_test_fixture","fixture-api-secret","fixture-webhook-secret"));
    }
    private sealed class TestGateway:IRazorpayApi
    {
        private GatewayOrder? order;
        private GatewayRefund? refund;
        private readonly string paymentId="pay_"+Guid.NewGuid().ToString("N");
        public bool Captured{get;set;}
        public bool AttemptFailed { get; set; }
        public int OrderCreates,RefundCreates;
        public Task<GatewayOrder> CreateOrderAsync(RazorpayCredentials keys,long amount,string receipt,CancellationToken ct)
        {OrderCreates++;order=new("order_"+Guid.NewGuid().ToString("N"),amount,"INR",receipt,"created");return Task.FromResult(order);}
        public Task<GatewayOrder> GetOrderAsync(RazorpayCredentials keys,string id,CancellationToken ct)=>Task.FromResult(order! with{Status=Captured?"paid":"created"});
        public Task<GatewayPayment> GetPaymentAsync(RazorpayCredentials keys,string id,CancellationToken ct)=>Task.FromResult(new GatewayPayment(AttemptFailed ? paymentId + "f" : paymentId,order!.Id,order.Amount,"INR",Captured?"captured":AttemptFailed?"failed":"authorized",Captured,refund?.Status=="processed"?refund.Amount:0));
        public async Task<IReadOnlyList<GatewayPayment>> GetOrderPaymentsAsync(RazorpayCredentials keys,string id,CancellationToken ct)=>[await GetPaymentAsync(keys,paymentId,ct)];
        public Task<GatewayRefund> CreateRefundAsync(RazorpayCredentials keys,string id,long amount,string receipt,CancellationToken ct)
        {RefundCreates++;refund=new("rfnd_"+Guid.NewGuid().ToString("N"),paymentId,amount,"INR",receipt,"pending");return Task.FromResult(refund);}
        public Task<GatewayRefund> GetRefundAsync(RazorpayCredentials keys,string id,string refundId,CancellationToken ct)
        {refund=refund! with{Status="processed"};return Task.FromResult(refund);}
    }
    [Fact]
    public async Task CartPaymentDispatchReturnRefundAndExpiryUseRealPostgres()
    {
        var connection=Environment.GetEnvironmentVariable("ELVORYSA_TEST_DB_CONNECTION");
        if(string.IsNullOrWhiteSpace(connection))return; // Optional DB suite; CI always supplies isolated database.
        var parsed=new NpgsqlConnectionStringBuilder(connection);
        Assert.Equal("elvorysa_ci_test",parsed.Database);
        await using var db=new ElvorysaDbContext(new DbContextOptionsBuilder<ElvorysaDbContext>().UseNpgsql(connection).UseSnakeCaseNamingConvention().Options);
        await db.Database.MigrateAsync();
        var ct=CancellationToken.None;var clock=TimeProvider.System;
        var suffix=Guid.NewGuid().ToString("N");
        var admin=new User{FirstName="CI",LastName="Admin",Email=$"admin-{suffix}@example.invalid",NormalizedEmail=$"ADMIN-{suffix.ToUpperInvariant()}@EXAMPLE.INVALID",PasswordHash="test-only",Role=Role.Admin};
        var customer=new User{FirstName="CI",LastName="Customer",Email=$"customer-{suffix}@example.invalid",NormalizedEmail=$"CUSTOMER-{suffix.ToUpperInvariant()}@EXAMPLE.INVALID",PasswordHash="test-only",Role=Role.Customer};
        db.Users.AddRange(admin,customer);await db.SaveChangesAsync(ct);
        var mailbox = new FixtureResetMailbox();
        var passwords = new Elvorysa.Infrastructure.Auth.PasswordService();
        var auth = new Elvorysa.Persistence.Auth.AuthService(db, passwords, null!, mailbox, clock,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Elvorysa.Persistence.Auth.AuthService>.Instance);
        Assert.Equal(AuthStatus.Success, (await auth.ForgotAsync(new(customer.Email), ct)).Status);
        var message = Assert.Single(mailbox.Messages);
        Assert.Equal(customer.Email, message.Email);
        var reset = new ResetPasswordRequest(message.Token, "fixture-only-updated-password");
        Assert.Equal(AuthStatus.Success, (await auth.ResetAsync(reset, ct)).Status);
        db.ChangeTracker.Clear();
        Assert.Equal(AuthStatus.InvalidToken, (await auth.ResetAsync(reset, ct)).Status);
        customer = await db.Users.SingleAsync(x => x.Id == customer.Id, ct);
        Assert.True(passwords.Verify(customer, reset.NewPassword, out _));

        var account=new Elvorysa.Persistence.Auth.CustomerAccountService(db,clock);
        customer.MobileVerified=true;await db.SaveChangesAsync(ct);
        var updated=await account.Update(customer.Id,new UpdateProfileRequest("Updated","Customer","9876543210"),ct);
        Assert.Equal("Updated",updated.FirstName);Assert.False(updated.MobileVerified);Assert.Equal(customer.Email,updated.Email);
        db.ChangeTracker.Clear();
        var addr=new AddressInput("Shipping","CI Customer","9876543210","First address",null,"Delhi","Delhi","110001");
        var first=Assert.Single(await account.SaveAddress(customer.Id,null,addr,ct));Assert.True(first.IsDefault);
        db.ChangeTracker.Clear();
        var all=await account.SaveAddress(customer.Id,null,addr with{AddressLine1="Second address",IsDefault=true},ct);
        var second=Assert.Single(all,x=>x.IsDefault);Assert.NotEqual(first.Id,second.Id);
        db.ChangeTracker.Clear();
        var other=new User{FirstName="Other",LastName="Customer",Email=$"other-{suffix}@example.invalid",NormalizedEmail=$"OTHER-{suffix.ToUpperInvariant()}@EXAMPLE.INVALID",PasswordHash="test-only",Role=Role.Customer};
        db.Users.Add(other);await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        Assert.Empty(await account.Addresses(other.Id,ct));
        var denied=await Assert.ThrowsAsync<Elvorysa.Application.Catalog.CatalogException>(()=>account.RemoveAddress(other.Id,second.Id,ct));
        Assert.Equal(404,denied.Status);db.ChangeTracker.Clear();
        var remaining=Assert.Single(await account.RemoveAddress(customer.Id,second.Id,ct));Assert.Equal(first.Id,remaining.Id);Assert.True(remaining.IsDefault);
        db.ChangeTracker.Clear();
        var config=new StoreConfiguration(db,clock);
        var inactiveTaxInput = new TaxRateInput("CI inactive tax " + suffix, 17m, IsActive: false);
        var inactiveTax = await config.SaveTax(null, inactiveTaxInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.False(Assert.Single(await config.Taxes(false, ct), x => x.Id == inactiveTax.Id).IsActive);
        Assert.DoesNotContain(await config.Taxes(true, ct), x => x.Id == inactiveTax.Id);
        await config.SaveTax(inactiveTax.Id, inactiveTaxInput with { IsActive = true }, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.Equal(17m, Assert.Single(await config.Taxes(true, ct), x => x.Id == inactiveTax.Id).Rate);
        await config.SaveTax(inactiveTax.Id, inactiveTaxInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.DoesNotContain(await config.Taxes(true, ct), x => x.Id == inactiveTax.Id);
        var tax=await config.SaveTax(null,new TaxRateInput("CI tax "+suffix,10),admin.Id,ct);
        var shipping=await config.SaveShipping(null,new ShippingMethodInput("CI shipping "+suffix,0,null,2),admin.Id,ct);
        var catalog=new CatalogManagementService(db,clock);
        var category=await catalog.SaveCategoryAsync(null,new CategoryInput("CI category "+suffix,"ci-category-"+suffix),admin.Id,ct);
        var brand=await catalog.SaveBrandAsync(null,new BrandInput("CI brand "+suffix,"ci-brand-"+suffix),admin.Id,ct);
        var attribute=await catalog.SaveAttributeAsync(null,new AttributeInput("CI SPF "+suffix,"spf_"+suffix,CatalogAttributeType.Number),admin.Id,ct);
        await catalog.SaveCategoryAttributeAsync(null,new CategoryAttributeInput(category,attribute,false,true,false),admin.Id,ct);
        var product=await catalog.SaveProductAsync(null,new ProductInput("CI product "+suffix,"ci-product-"+suffix,brand,"Test fixture",category,[category],[new SpecificationInput(attribute,NumberValue:50)],[new VariantInput(null,"CI-"+suffix,120,100,50,[],OpeningQuantity:10)],[],CatalogProductStatus.Active,TaxRateId:tax.Id),admin.Id,true,ct);
        db.ChangeTracker.Clear();
        var variant=await db.ProductVariants.AsNoTracking().SingleAsync(x=>x.ProductId==product,ct);
        var emptySku = new VariantInput(null, "CI-EMPTY-" + suffix, 120, 100, 50, []);
        var disposable = new ProductInput("CI editable " + suffix, "ci-editable-" + suffix, brand, "Fixture", category,
            [category], [], [emptySku], [], CatalogProductStatus.Active, TaxRateId: tax.Id);
        var draftProduct = disposable with { Status = CatalogProductStatus.Draft, Variants = [emptySku with { IsActive = false }] };
        var editableId = await catalog.SaveProductAsync(null, draftProduct, admin.Id, true, ct);
        db.ChangeTracker.Clear();
        var editable = await catalog.GetProductAsync(editableId, true, ct);
        var existingSku = Assert.Single(editable.Variants);
        Assert.False(existingSku.IsActive);
        var revised = disposable with { Name = "CI revised " + suffix, Variants = [emptySku with { Id = existingSku.Id, SellingPrice = 90 }] };
        await catalog.SaveProductAsync(editableId, revised, admin.Id, true, ct);
        db.ChangeTracker.Clear();
        var saved = await catalog.GetProductAsync(editableId, true, ct);
        Assert.Equal(revised.Name, saved.Name);
        Assert.Equal(90m, Assert.Single(saved.Variants).SellingPrice);
        var publicSku = Assert.Single((await catalog.GetPublicProductAsync(disposable.Slug, ct)).Variants);
        Assert.Equal(existingSku.Id, publicSku.Id);
        Assert.Equal(90m, publicSku.SellingPrice);
        await catalog.ArchiveProductAsync(editableId, admin.Id, ct);
        db.ChangeTracker.Clear();
        var archived = await Assert.ThrowsAsync<Elvorysa.Application.Catalog.CatalogException>(() => catalog.GetPublicProductAsync(disposable.Slug, ct));
        Assert.Equal(404, archived.Status);
        var reader=new CatalogReader(db);
        // Inactive masters created by an admin must not leak into the storefront.
        var hiddenCategoryInput = new CategoryInput("CI inactive category " + suffix, "ci-inactive-category-" + suffix, IsActive: false);
        var hiddenBrandInput = new BrandInput("CI inactive brand " + suffix, "ci-inactive-brand-" + suffix, IsActive: false);
        var hiddenCategoryId = await catalog.SaveCategoryAsync(null, hiddenCategoryInput, admin.Id, ct);
        var hiddenBrandId = await catalog.SaveBrandAsync(null, hiddenBrandInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.False((await db.Categories.AsNoTracking().SingleAsync(x => x.Id == hiddenCategoryId, ct)).IsActive);
        Assert.False((await db.Brands.AsNoTracking().SingleAsync(x => x.Id == hiddenBrandId, ct)).IsActive);
        Assert.DoesNotContain(await reader.CategoriesAsync(ct), x => x.Id == hiddenCategoryId);
        Assert.DoesNotContain(await reader.BrandsAsync(ct), x => x.Id == hiddenBrandId);
        await catalog.SaveCategoryAsync(hiddenCategoryId, hiddenCategoryInput with { IsActive = true }, admin.Id, ct);
        await catalog.SaveBrandAsync(hiddenBrandId, hiddenBrandInput with { IsActive = true }, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.Contains(await reader.CategoriesAsync(ct), x => x.Id == hiddenCategoryId);
        Assert.Contains(await reader.BrandsAsync(ct), x => x.Id == hiddenBrandId);
        await catalog.ArchiveCategoryAsync(hiddenCategoryId, admin.Id, ct);
        await catalog.ArchiveBrandAsync(hiddenBrandId, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.DoesNotContain(await reader.CategoriesAsync(ct), x => x.Id == hiddenCategoryId);
        Assert.DoesNotContain(await reader.BrandsAsync(ct), x => x.Id == hiddenBrandId);

        var cms=new Elvorysa.Persistence.Content.CmsService(db,null!,clock,reader);
        var thumbnail="/uploads/cms/ci-"+suffix+".png";
        db.ProductImages.Add(new ProductImage{ProductId=product,ImageUrl=thumbnail,IsPrimary=true,DisplayOrder=2});
        db.ProductImages.Add(new ProductImage{ProductId=product,ImageUrl="/uploads/cms/secondary-"+suffix+".png",IsPrimary=false,DisplayOrder=0});
        await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        var selectedProduct=Assert.Single(await cms.SelectedOptions("products",[Guid.NewGuid(),product],ct));
        Assert.Equal(thumbnail,selectedProduct.ImageUrl);
        Assert.Equal(product,selectedProduct.Id);
        Assert.Equal("CI product "+suffix,selectedProduct.Name);
        var searchedProduct=Assert.Single((await cms.Options("products",new CmsSearch("CI product "+suffix),ct)).Items);
        Assert.Equal(product,searchedProduct.Id);
        Assert.Equal(thumbnail,searchedProduct.ImageUrl);
        Assert.Equal(category,Assert.Single(await cms.SelectedOptions("categories",[category],ct)).Id);
        Assert.Equal(brand,Assert.Single(await cms.SelectedOptions("brands",[brand],ct)).Id);
        Assert.Equal("categories",CmsSectionTypes.Normalize(" Categories "));
        Assert.Equal("collections",CmsSectionTypes.Normalize("Collection"));
        var heroA=new Elvorysa.Domain.Content.Banner{Title="CI hero A "+suffix,DesktopImageUrl=thumbnail,CreatedBy=admin.Id};
        var heroB=new Elvorysa.Domain.Content.Banner{Title="CI hero B "+suffix,DesktopImageUrl="/uploads/cms/hero-b-"+suffix+".png",CreatedBy=admin.Id,IsActive=false};
        var heroDeleted=new Elvorysa.Domain.Content.Banner{Title="CI hero deleted "+suffix,DesktopImageUrl=thumbnail,CreatedBy=admin.Id,IsDeleted=true};
        var collection=new Elvorysa.Domain.Marketing.Collection{Name="CI collection "+suffix,Slug="ci-collection-"+suffix,ImageUrl=thumbnail,CreatedBy=admin.Id};
        db.Banners.AddRange(heroA,heroB,heroDeleted);db.Collections.Add(collection);
        await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        var heroes=await cms.SelectedOptions("hero",[heroB.Id,Guid.NewGuid(),heroDeleted.Id,heroA.Id],ct);
        Assert.Equal(new[]{heroB.Id,heroA.Id},heroes.Select(x=>x.Id).ToArray());
        Assert.Equal(heroB.Title,heroes[0].Name);
        Assert.Equal(heroB.DesktopImageUrl,heroes[0].ImageUrl);
        Assert.Equal(heroA.DesktopImageUrl,heroes[1].ImageUrl);
        var heroPage=await cms.Options("hero",new CmsSearch("CI hero A "+suffix,1,1),ct);
        Assert.Equal(1,heroPage.TotalCount);
        Assert.Equal(heroA.Id,Assert.Single(heroPage.Items).Id);
        var collectionOption=Assert.Single(await cms.SelectedOptions("collections",[collection.Id],ct));
        Assert.Equal(collection.Name,collectionOption.Name);
        Assert.Equal(thumbnail,collectionOption.ImageUrl);
        Assert.Equal(collection.Id,Assert.Single((await cms.Options("collections",new CmsSearch(collection.Name),ct)).Items).Id);
        Assert.Empty(await cms.SelectedOptions("hero",[],ct));
        var sectionInput = new CmsSectionInput { Type = "products", Title = "CI draft " + suffix, IsActive = false, ItemIds = [product] };
        var section = await cms.SaveSection(null, sectionInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.DoesNotContain((await cms.Homepage(ct)).Sections, x => x.Title == section.Title);
        sectionInput.IsActive = true;
        sectionInput.Title = "CI published " + suffix;
        await cms.SaveSection(section.Id, sectionInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        var published = Assert.Single((await cms.Homepage(ct)).Sections, x => x.Title == sectionInput.Title);
        Assert.Equal(product, Assert.Single(published.Products).Id);
        sectionInput.IsActive = false;
        await cms.SaveSection(section.Id, sectionInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.DoesNotContain((await cms.Homepage(ct)).Sections, x => x.Title == sectionInput.Title);

        var draftBanner = await cms.SaveBanner(null, new CmsBannerInput { Title = "Hidden " + suffix, DesktopImageUrl = thumbnail, IsActive = false }, admin.Id, ct);
        var draftCollection = await cms.SaveCollection(null, new CmsCollectionInput { Name = "Hidden " + suffix, Slug = "hidden-" + suffix, ProductIds = [product], IsActive = false }, admin.Id, ct);
        db.ChangeTracker.Clear();
        var storedBanner = Assert.Single((await cms.Banners(new CmsSearch(draftBanner.Title), ct)).Items);
        var publicCollections = await cms.PublicCollections(new CmsSearch(draftCollection.Name), ct);
        Assert.Equal((false, 0), (storedBanner.IsActive, publicCollections.TotalCount));

        var facets=await reader.FiltersAsync(category,ct);
        Assert.Equal(100m,facets.MaxPrice);
        var facet=Assert.Single(facets.Attributes);
        var option=Assert.Single(facet.Options);
        Assert.Equal("50",option.Label);
        var matched=await reader.ProductsAsync(new ProductSearch(CategoryId:category,Sort:"low",Filters:[option.Key]),ct);
        Assert.Equal(product,Assert.Single(matched.Items).Id);
        Assert.Empty((await reader.ProductsAsync(new ProductSearch(CategoryId:category,Filters:[attribute.ToString("D")+":n:30"]),ct)).Items);
        // Disabled attribute definitions and choices must retain the admin's selection.
        var inactiveAttribute = await catalog.SaveAttributeAsync(null,
            new AttributeInput("CI hidden attribute " + suffix, "hidden_" + suffix, CatalogAttributeType.Text, IsActive: false), admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.False((await db.Attributes.AsNoTracking().SingleAsync(x => x.Id == inactiveAttribute, ct)).IsActive);
        var dropdown = await catalog.SaveAttributeAsync(null,
            new AttributeInput("CI dropdown " + suffix, "dropdown_" + suffix, CatalogAttributeType.Dropdown), admin.Id, ct);
        var disabledChoiceInput = new AttributeValueInput(dropdown, "Hidden choice", IsActive: false);
        var disabledChoice = await catalog.SaveAttributeValueAsync(null, disabledChoiceInput, admin.Id, ct);
        var dropdownCategory = await catalog.SaveCategoryAsync(null,
            new CategoryInput("CI dropdown category " + suffix, "ci-dropdown-category-" + suffix), admin.Id, ct);
        await catalog.SaveCategoryAttributeAsync(null, new CategoryAttributeInput(dropdownCategory, dropdown), admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.False((await db.AttributeValues.AsNoTracking().SingleAsync(x => x.Id == disabledChoice, ct)).IsActive);
        var effectiveDropdown = Assert.Single(await catalog.EffectiveAttributesAsync(dropdownCategory, ct), x => x.AttributeId == dropdown);
        Assert.DoesNotContain(effectiveDropdown.Values, x => x.Id == disabledChoice);
        await catalog.SaveAttributeValueAsync(disabledChoice, disabledChoiceInput with { IsActive = true }, admin.Id, ct);
        db.ChangeTracker.Clear();
        effectiveDropdown = Assert.Single(await catalog.EffectiveAttributesAsync(dropdownCategory, ct), x => x.AttributeId == dropdown);
        Assert.Contains(effectiveDropdown.Values, x => x.Id == disabledChoice);

        // Legacy duplicate masters remain physically separate, but their storefront
        // links must resolve the same underlying catalog without losing products.
        var aliasCategory=new Category{Name="CI category "+suffix,Slug="ci-category-alias-"+suffix,CreatedBy=admin.Id};
        var aliasBrand=new Brand{Name="CI brand "+suffix,Slug="ci-brand-alias-"+suffix,CreatedBy=admin.Id};
        db.Categories.Add(aliasCategory);db.Brands.Add(aliasBrand);await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        var publicCategory=Assert.Single(await reader.CategoriesAsync(ct),x=>x.Name=="CI category "+suffix);
        var publicBrand=Assert.Single(await reader.BrandsAsync(ct),x=>x.Name=="CI brand "+suffix);
        Assert.Contains(category,new[]{publicCategory.Id}.Concat(publicCategory.AliasIds??[]));
        Assert.Contains(aliasCategory.Id,new[]{publicCategory.Id}.Concat(publicCategory.AliasIds??[]));
        Assert.Contains(brand,new[]{publicBrand.Id}.Concat(publicBrand.AliasIds??[]));
        Assert.Contains(aliasBrand.Id,new[]{publicBrand.Id}.Concat(publicBrand.AliasIds??[]));
        var aliasMatches=await reader.ProductsAsync(new ProductSearch(CategoryId:aliasCategory.Id,BrandId:aliasBrand.Id,Filters:[option.Key]),ct);
        Assert.Equal(product,Assert.Single(aliasMatches.Items).Id);
        Assert.Equal(100m,(await reader.FiltersAsync(aliasCategory.Id,ct)).MaxPrice);
        var stock=new InventoryService(db,clock);var creds=new TestCredentials();var gateway=new TestGateway();
        var originalValuation = await stock.ReportAsync(ct);
        var increase = new StockAdjustmentRequest(Guid.NewGuid(), ManualStockOperation.StockIn, 2, "CI inventory receipt");
        var movement = await stock.AdjustAsync(variant.Id, increase, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.Equal(movement.Id, (await stock.AdjustAsync(variant.Id, increase, admin.Id, ct)).Id);
        db.ChangeTracker.Clear();
        var increasedValuation = await stock.ReportAsync(ct);
        Assert.Equal(originalValuation.CostValue + 100m, increasedValuation.CostValue);
        Assert.Equal(originalValuation.AvailableCostValue + 100m, increasedValuation.AvailableCostValue);
        var history = await stock.HistoryAsync(new StockHistorySearch(VariantId: variant.Id), ct);
        Assert.Single(history.Items, x => x.Id == movement.Id && x.QuantityChange == 2 && x.CreatedBy == admin.Id);
        await stock.AdjustAsync(variant.Id, new(Guid.NewGuid(), ManualStockOperation.StockOut, 2, "CI inventory reversal"), admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.Equal(originalValuation.CostValue, (await stock.ReportAsync(ct)).CostValue);

        var options=Options.Create(new RazorpayCheckoutOptions{Enabled=true,Mode="Test"});
        var checkout=new CheckoutService(db,stock,creds,options,clock,new Elvorysa.Persistence.Settings.StoreSettingsService(db,clock));
        var shopping=new ShoppingService(db,clock);var fulfillment=new FulfillmentService(db,stock,clock);
        var payments=new RazorpayPayments(db,creds,gateway,options,clock);
        var cart=await shopping.SetItem(customer.Id,variant.Id,2,ct);Assert.Single(cart.Items);
        Assert.Single(await shopping.SetWish(customer.Id,product,true,ct));
        db.ChangeTracker.Clear();
        Assert.Empty(await shopping.SetWish(customer.Id,product,false,ct));
        db.ChangeTracker.Clear();
        Assert.Empty(await shopping.SetWish(customer.Id,product,false,ct));
        var items=new[]{new CheckoutLine(variant.Id,2)};
        var quote=await checkout.Quote(customer.Id,new(items,shipping.Id),ct);Assert.Equal(220m,quote.Total);
        // Exercise real PostgreSQL coupon evaluation without changing the remaining payment fixture.
        var manualCoupon=new Elvorysa.Domain.Marketing.Coupon{Code="CI-M-"+suffix.ToUpperInvariant(),DiscountType="Percentage",DiscountValue=10,IsActive=true,CreatedBy=admin.Id};
        var automaticCoupon=new Elvorysa.Domain.Marketing.Coupon{Code="CI-A-"+suffix.ToUpperInvariant(),DiscountType="Percentage",DiscountValue=5,Automatic=true,IsActive=true,CreatedBy=admin.Id};
        db.Coupons.AddRange(manualCoupon,automaticCoupon);
        db.CouponProducts.AddRange(new Elvorysa.Domain.Marketing.CouponProduct{CouponId=manualCoupon.Id,ProductId=product},new Elvorysa.Domain.Marketing.CouponProduct{CouponId=automaticCoupon.Id,ProductId=product});
        await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        options.Value.CouponsEnabled=true;options.Value.AutomaticPromotionsEnabled=true;
        var marketing = new Elvorysa.Persistence.Marketing.MarketingService(db, clock, options);
        var promo = new CouponInput { Code = "QA" + suffix[..12], DiscountValue = 15, ProductIds = [product], IsActive = false };
        var savedPromo = await marketing.SaveCoupon(null, promo, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.False((await db.Coupons.AsNoTracking().SingleAsync(x => x.Id == savedPromo.Id, ct)).IsActive);
        await Assert.ThrowsAsync<GatewayConfigurationException>(() => checkout.Quote(customer.Id, new(items, shipping.Id, promo.Code), ct));
        promo.IsActive = true;
        await marketing.SaveCoupon(savedPromo.Id, promo, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.Equal(187m, (await checkout.Quote(customer.Id, new(items, shipping.Id, promo.Code), ct)).Total);
        promo.IsActive = false;
        await marketing.SaveCoupon(savedPromo.Id, promo, admin.Id, ct);
        db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<GatewayConfigurationException>(() => checkout.Quote(customer.Id, new(items, shipping.Id, promo.Code), ct));
        await marketing.ArchiveCoupon(savedPromo.Id, admin.Id, ct);
        db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<GatewayConfigurationException>(() => checkout.Quote(customer.Id, new(items, shipping.Id, promo.Code), ct));
        var couponQuote=await checkout.Quote(customer.Id,new(items,shipping.Id,manualCoupon.Code.ToLowerInvariant()),ct);
        Assert.Equal(manualCoupon.Code,couponQuote.CouponCode);Assert.Equal(20m,couponQuote.Discount);Assert.Equal(198m,couponQuote.Total);Assert.False(couponQuote.AutomaticPromotion);
        var automaticQuote=await checkout.Quote(customer.Id,new(items,shipping.Id),ct);
        Assert.True(automaticQuote.AutomaticPromotion);Assert.Equal(209m,automaticQuote.Total);
        await Assert.ThrowsAsync<GatewayConfigurationException>(()=>checkout.Quote(customer.Id,new(items,shipping.Id,"INVALID-"+suffix),ct));
        options.Value.CouponsEnabled=false;options.Value.AutomaticPromotionsEnabled=false;
        // A separately marketed bundle must stay private until explicitly activated.
        var bundleParent = disposable with
        {
            Name = "CI bundle parent " + suffix,
            Slug = "ci-bundle-parent-" + suffix,
            Status = CatalogProductStatus.Draft,
            Variants = [emptySku with { Sku = "CI-BUNDLE-" + suffix }]
        };
        var bundleProductId = await catalog.SaveProductAsync(null, bundleParent, admin.Id, true, ct);
        db.ChangeTracker.Clear();
        var bundleInput = new BundleInput
        {
            ProductId = bundleProductId, Name = "CI bundle " + suffix,
            Items = [new BundleItemInput(variant.Id, 1)], BundlePrice = 80m, IsActive = false
        };
        var draftBundle = await marketing.SaveBundle(null, bundleInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.False((await db.ProductBundles.AsNoTracking().SingleAsync(x => x.Id == draftBundle.Id, ct)).IsActive);
        options.Value.BundlesEnabled = true;
        Assert.DoesNotContain((await marketing.PublicOffers(ct)).Bundles, x => x.Id == draftBundle.Id);
        bundleInput.IsActive = true;
        await marketing.SaveBundle(draftBundle.Id, bundleInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.Equal(80m, Assert.Single((await marketing.PublicOffers(ct)).Bundles, x => x.Id == draftBundle.Id).Price);
        bundleInput.IsActive = false;
        await marketing.SaveBundle(draftBundle.Id, bundleInput, admin.Id, ct);
        db.ChangeTracker.Clear();
        await marketing.ArchiveBundle(draftBundle.Id, admin.Id, ct);
        db.ChangeTracker.Clear();
        Assert.DoesNotContain((await marketing.PublicOffers(ct)).Bundles, x => x.Id == draftBundle.Id);
        options.Value.BundlesEnabled = false;

        var address=new CheckoutAddress("CI customer","9999999999","Test address",null,"Delhi","Delhi","110001");
        var request=new PlaceCheckoutOrderRequest(Guid.NewGuid(),items,shipping.Id,address,quote.Total,cart.Id);
        var order=await checkout.Place(customer.Id,request,ct);db.ChangeTracker.Clear();
        Assert.Equal(order.OrderId,(await checkout.Place(customer.Id,request,ct)).OrderId);db.ChangeTracker.Clear();
        Assert.Single(await fulfillment.Notifications(ct),x=>x.OrderId==order.OrderId&&x.Title=="New order received");
        Assert.Equal(order.OrderId,Assert.Single((await fulfillment.Orders(1,ct,order.OrderId)).Items).Id);
        var detail=await fulfillment.OrderDetails(order.OrderId,ct);
        Assert.Equal(order.OrderId,detail.Order.OrderId);
        Assert.Equal(thumbnail,Assert.Single(detail.Order.Items).ImageUrl);
        Assert.Equal("ci-product-"+suffix,Assert.Single(detail.Order.Items).ProductSlug);
        Assert.NotNull(detail.Order.ShippingAddress);
        await Assert.ThrowsAsync<GatewayConfigurationException>(()=>checkout.Get(other.Id,order.OrderId,ct));
        Assert.Empty((await shopping.Cart(customer.Id,ct)).Items);db.ChangeTracker.Clear();
        Assert.Equal(2,(await db.Inventory.AsNoTracking().SingleAsync(x=>x.ProductVariantId==variant.Id,ct)).ReservedQuantity);
        var session=await payments.CreateAsync(order.OrderId,customer.Id,ct);db.ChangeTracker.Clear();
        Assert.Equal(session.GatewayOrderId,(await payments.CreateAsync(order.OrderId,customer.Id,ct)).GatewayOrderId);Assert.Equal(1,gateway.OrderCreates);db.ChangeTracker.Clear();
        gateway.AttemptFailed = true;
        var fixtureKeys = await creds.ReadAsync(PaymentGatewayMode.Test, ct);
        var failedAttempt = Assert.Single(await gateway.GetOrderPaymentsAsync(fixtureKeys, session.GatewayOrderId, ct));
        var failedSignature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(fixtureKeys.KeySecret),
            Encoding.UTF8.GetBytes(session.GatewayOrderId + "|" + failedAttempt.Id)));
        var failedResult = await payments.VerifyAsync(order.OrderId, customer.Id, new(session.GatewayOrderId, failedAttempt.Id, failedSignature), ct);
        Assert.NotEqual("Paid", failedResult.Status);
        db.ChangeTracker.Clear();
        Assert.Equal(2, (await stock.GetAsync(variant.Id, ct)).ReservedQuantity);
        Assert.Single(await db.PaymentTransactions.AsNoTracking().Where(x => x.Type == "RazorpayAttemptFailed" && x.GatewayReference == failedAttempt.Id).ToListAsync(ct));
        gateway.AttemptFailed = false;
        // Created provider intent prevents unsafe stock release.
        Assert.False(await fulfillment.CancelUnstarted(order.OrderId,ct));db.ChangeTracker.Clear();
        Assert.False(await fulfillment.CancelCustomerUnstarted(order.OrderId,customer.Id,ct));db.ChangeTracker.Clear();
        Assert.NotNull((await checkout.Get(customer.Id,order.OrderId,ct)).CancellationRequestedAt);
        Assert.Single(await fulfillment.Notifications(ct),x=>x.OrderId==order.OrderId&&x.Title=="Cancellation requested");
        await Assert.ThrowsAsync<GatewayConfigurationException>(()=>payments.CreateAsync(order.OrderId,customer.Id,ct));db.ChangeTracker.Clear();
        gateway.Captured=true;
        var remote=Assert.Single(await gateway.GetOrderPaymentsAsync(await creds.ReadAsync(PaymentGatewayMode.Test,ct),session.GatewayOrderId,ct));
        var signature=Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("fixture-api-secret"),Encoding.UTF8.GetBytes(session.GatewayOrderId+"|"+remote.Id)));
        Assert.Equal("Paid",(await payments.VerifyAsync(order.OrderId,customer.Id,new(session.GatewayOrderId,remote.Id,signature),ct)).Status);db.ChangeTracker.Clear();
        Assert.Single(await fulfillment.Notifications(ct),x=>x.OrderId==order.OrderId&&x.Title=="Payment received");
        var paymentList=await payments.ListAsync(new RazorpayPaymentSearch(1,100),ct);
        var listed=Assert.Single(paymentList.Items,x=>x.OrderId==order.OrderId);
        Assert.Equal("Paid",listed.Status);Assert.Equal(PaymentGatewayMode.Test,listed.Mode);
        Assert.Equal(remote.Id,listed.GatewayPaymentId);
        Assert.Equal(session.GatewayOrderId,listed.GatewayOrderId);
        var finance=new Elvorysa.Persistence.Finance.FinanceReader(db);
        var today=Elvorysa.Application.Finance.FinanceDates.IndiaDate(clock.GetUtcNow());
        var preview=await finance.Preview(order.OrderId,PaymentGatewayMode.Test,ct);
        Assert.Equal(order.OrderId,preview.OrderId);Assert.Equal(220m,preview.Total);
        Assert.DoesNotContain((await finance.Invoices(new FinanceSearch(today.AddDays(-1),today,PaymentGatewayMode.Test),ct)).Items,x=>x.OrderId==order.OrderId);
        var gst=new Elvorysa.Persistence.Finance.GstInvoiceService(db,Options.Create(new Elvorysa.Application.Finance.GstInvoiceOptions{Enabled=true}),null!,clock);
        var blockedInvoice=await Assert.ThrowsAsync<GatewayConfigurationException>(()=>gst.Issue(order.OrderId,admin.Id,ct));
        Assert.Contains("Test orders",blockedInvoice.Message);
        Assert.False(await db.Invoices.AnyAsync(x=>x.OrderId==order.OrderId,ct));
        var evt=new PaymentWebhookEvent{Provider="Razorpay",Mode="Test",EventId="evt-"+suffix,EventType="payment.captured",PayloadHash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(suffix))),GatewayOrderId=session.GatewayOrderId,GatewayPaymentId=remote.Id,AmountMinor=22000,Currency="INR",ReceivedAt=clock.GetUtcNow(),Status="Pending"};
        db.PaymentWebhookEvents.Add(evt);await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        await payments.ReconcilePaymentEvent(evt.Id,ct);db.ChangeTracker.Clear();
        Assert.Equal("Processed",(await db.PaymentWebhookEvents.AsNoTracking().SingleAsync(x=>x.Id==evt.Id,ct)).Status);
        await Assert.ThrowsAsync<GatewayConfigurationException>(()=>fulfillment.Transition(order.OrderId,admin.Id,new("Processing"),ct));db.ChangeTracker.Clear();
        Assert.True(await fulfillment.WithdrawCancellation(order.OrderId,customer.Id,ct));db.ChangeTracker.Clear();
        Assert.Null((await checkout.Get(customer.Id,order.OrderId,ct)).CancellationRequestedAt);
        await fulfillment.Transition(order.OrderId,admin.Id,new("Processing"),ct);db.ChangeTracker.Clear();
        await fulfillment.Transition(order.OrderId,admin.Id,new("Packed"),ct);db.ChangeTracker.Clear();
        await fulfillment.Transition(order.OrderId,admin.Id,new("Shipped","CI courier","CI-"+suffix),ct);db.ChangeTracker.Clear();
        await fulfillment.Transition(order.OrderId,admin.Id,new("Delivered"),ct);db.ChangeTracker.Clear();
        var shipped=await db.Inventory.AsNoTracking().SingleAsync(x=>x.ProductVariantId==variant.Id,ct);
        Assert.Equal(8,shipped.Quantity);Assert.Equal(0,shipped.ReservedQuantity);
        var line=Assert.Single(await fulfillment.Returnable(customer.Id,order.OrderId,ct));
        var rr=await fulfillment.RequestReturn(customer.Id,new(Guid.NewGuid(),order.OrderId,line.Id,1,"CI return"),ct);db.ChangeTracker.Clear();
        Assert.Single(await fulfillment.Notifications(ct),x=>x.OrderId==order.OrderId&&x.Kind=="return"&&x.Id==rr.Id);
        Assert.Equal(order.OrderId,(await fulfillment.ReturnDetails(rr.Id,ct)).OrderId);
        Assert.Equal(rr.Id,Assert.Single((await fulfillment.OrderDetails(order.OrderId,ct)).Returns).Id);
        await fulfillment.TransitionReturn(rr.Id,admin.Id,new("Approved"),ct);db.ChangeTracker.Clear();
        await fulfillment.TransitionReturn(rr.Id,admin.Id,new("Received"),ct);db.ChangeTracker.Clear();
        var inspected=await fulfillment.TransitionReturn(rr.Id,admin.Id,new("Inspected","Sellable"),ct);db.ChangeTracker.Clear();
        Assert.Equal(110m,inspected.RefundAmount);
        Assert.Equal(9,(await db.Inventory.AsNoTracking().SingleAsync(x=>x.ProductVariantId==variant.Id,ct)).Quantity);
        var refund=await payments.Create(rr.Id,admin.Id,110m,ct);db.ChangeTracker.Clear();
        Assert.Equal("Processing",refund.Status);Assert.NotNull(refund.GatewayRefundId);
        var final=await payments.Recover(refund.Id,refund.GatewayRefundId!,ct);db.ChangeTracker.Clear();
        Assert.Equal("Succeeded",final.Status);Assert.Equal(1,gateway.RefundCreates);
        Assert.Single(await fulfillment.Notifications(ct),x=>x.OrderId==order.OrderId&&x.Kind=="refund"&&x.Id==refund.Id);
        Assert.Equal("PartiallyRefunded",(await checkout.Get(customer.Id,order.OrderId,ct)).PaymentStatus);
        var unpaid=await checkout.Place(customer.Id,new(Guid.NewGuid(),[new(variant.Id,1)],shipping.Id,address,110m),ct);db.ChangeTracker.Clear();
        Assert.True(await fulfillment.CancelUnstarted(unpaid.OrderId,ct));db.ChangeTracker.Clear();
        Assert.False(await fulfillment.CancelUnstarted(unpaid.OrderId,ct));
        Assert.Equal("Cancelled",(await checkout.Get(customer.Id,unpaid.OrderId,ct)).OrderStatus);
        Assert.Single(await fulfillment.Notifications(ct),x=>x.OrderId==unpaid.OrderId&&x.Title=="Order cancelled");
        Assert.Equal(0,(await db.Inventory.AsNoTracking().SingleAsync(x=>x.ProductVariantId==variant.Id,ct)).ReservedQuantity);

        // Guest cart merge is atomic and retry-safe, not an additive merge.
        var guest=new MergeGuestCartRequest([new(variant.Id,2)]);
        var merged=await shopping.MergeGuest(other.Id,guest,ct);db.ChangeTracker.Clear();
        Assert.Empty(merged.SkippedVariants);Assert.Equal(2,Assert.Single(merged.Cart.Items).Quantity);
        Assert.Equal(2,Assert.Single((await shopping.MergeGuest(other.Id,guest,ct)).Cart.Items).Quantity);db.ChangeTracker.Clear();
        // Controlled balances in isolated CI DB; no production credits.
        var wallet=new Elvorysa.Domain.Rewards.Wallet{UserId=other.Id,Balance=200m};
        var loyalty=new Elvorysa.Domain.Rewards.LoyaltyAccount{UserId=other.Id,AvailablePoints=100,LifetimePoints=100};
        db.Wallets.Add(wallet);db.LoyaltyAccounts.Add(loyalty);await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        options.Value.WalletRedemptionEnabled=true;options.Value.LoyaltyRedemptionEnabled=true;options.Value.LoyaltyRupeesPerPoint=1m;
        var mixedQuote=await checkout.Quote(other.Id,new([new(variant.Id,1)],shipping.Id,WalletAmount:10m,LoyaltyPoints:30),ct);
        Assert.Equal(70m,mixedQuote.Total);Assert.Equal(30m,mixedQuote.LoyaltyAmount);
        var mixed=await checkout.Place(other.Id,new(Guid.NewGuid(),[new(variant.Id,1)],shipping.Id,address,mixedQuote.Total,WalletAmount:10m,LoyaltyPoints:30,LoyaltyAmount:30m),ct);db.ChangeTracker.Clear();
        Assert.Equal(190m,(await db.Wallets.AsNoTracking().SingleAsync(x=>x.Id==wallet.Id,ct)).Balance);
        Assert.Equal(70L,(await db.LoyaltyAccounts.AsNoTracking().SingleAsync(x=>x.Id==loyalty.Id,ct)).AvailablePoints);
        Assert.True(await fulfillment.CancelCustomerUnstarted(mixed.OrderId,other.Id,ct));db.ChangeTracker.Clear();
        Assert.Equal(200m,(await db.Wallets.AsNoTracking().SingleAsync(x=>x.Id==wallet.Id,ct)).Balance);
        Assert.Equal(100L,(await db.LoyaltyAccounts.AsNoTracking().SingleAsync(x=>x.Id==loyalty.Id,ct)).AvailablePoints);
        // Fully credit-funded checkout creates no gateway order; refund restores the same wallet.
        options.Value.FullCreditCheckoutEnabled=true;
        var credit=await checkout.Place(other.Id,new(Guid.NewGuid(),[new(variant.Id,1)],shipping.Id,address,0m,WalletAmount:110m),ct);db.ChangeTracker.Clear();
        Assert.Equal("Paid",credit.PaymentStatus);
        Assert.Equal("StoreCredits",(await db.Payments.AsNoTracking().SingleAsync(x=>x.OrderId==credit.OrderId,ct)).Gateway);
        Assert.Equal(1,gateway.OrderCreates);
        Assert.Equal(90m,(await db.Wallets.AsNoTracking().SingleAsync(x=>x.Id==wallet.Id,ct)).Balance);
        await fulfillment.Transition(credit.OrderId,admin.Id,new("Processing"),ct);db.ChangeTracker.Clear();
        await fulfillment.Transition(credit.OrderId,admin.Id,new("Packed"),ct);db.ChangeTracker.Clear();
        await fulfillment.Transition(credit.OrderId,admin.Id,new("Shipped","CI courier","CI-credit-"+suffix),ct);db.ChangeTracker.Clear();
        await fulfillment.Transition(credit.OrderId,admin.Id,new("Delivered"),ct);db.ChangeTracker.Clear();
        var creditRow=await db.Orders.SingleAsync(o=>o.Id==credit.OrderId,ct);
        creditRow.ReturnWindowDays=1;
        var shippedCredit=await db.Shipments.SingleAsync(x=>x.OrderId==credit.OrderId,ct);
        shippedCredit.DeliveredAt=clock.GetUtcNow().AddDays(-2);
        await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        Assert.Empty(await fulfillment.Returnable(other.Id,credit.OrderId,ct));
        shippedCredit=await db.Shipments.SingleAsync(x=>x.OrderId==credit.OrderId,ct);
        shippedCredit.DeliveredAt=clock.GetUtcNow();
        await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
        var creditLine=Assert.Single(await fulfillment.Returnable(other.Id,credit.OrderId,ct));
        var creditReturn=await fulfillment.RequestReturn(other.Id,new(Guid.NewGuid(),credit.OrderId,creditLine.Id,1,"CI credit return"),ct);db.ChangeTracker.Clear();
        await fulfillment.TransitionReturn(creditReturn.Id,admin.Id,new("Approved"),ct);db.ChangeTracker.Clear();
        await fulfillment.TransitionReturn(creditReturn.Id,admin.Id,new("Received"),ct);db.ChangeTracker.Clear();
        await fulfillment.TransitionReturn(creditReturn.Id,admin.Id,new("Inspected","Sellable"),ct);db.ChangeTracker.Clear();
        var creditRefund=await payments.Create(creditReturn.Id,admin.Id,110m,ct);db.ChangeTracker.Clear();
        Assert.Equal("Succeeded",creditRefund.Status);Assert.Equal(1,gateway.RefundCreates);
        Assert.Equal(200m,(await db.Wallets.AsNoTracking().SingleAsync(x=>x.Id==wallet.Id,ct)).Balance);
        Assert.Equal(creditRefund.Id,(await payments.Create(creditReturn.Id,admin.Id,110m,ct)).Id);db.ChangeTracker.Clear();
        var day=Elvorysa.Application.Finance.FinanceDates.IndiaDate(clock.GetUtcNow());
        var report=await finance.Sales(new FinanceSearch(day,day,PaymentGatewayMode.Test,Query:credit.OrderNumber),ct);
        var sale=Assert.Single(report.Items);
        Assert.Equal(0m,sale.Captured);Assert.Equal(110m,sale.StoreCreditsApplied);Assert.Equal(110m,sale.WalletRefunded);
        Assert.Equal(0m,sale.LifetimeRefunded);
        var period = new FinanceSearch(day.AddDays(-1), day, PaymentGatewayMode.Test);
        var productReport = Assert.Single((await finance.Products(period with { Query = variant.Sku }, ct)).Items);
        Assert.Equal((3, 330m, 30m), (productReport.Units, productReport.GrossLineTotal, productReport.Tax));
        var customerReport = Assert.Single((await finance.Customers(period with { Query = "Updated Customer" }, ct)).Items, row => row.UserId == customer.Id);
        Assert.Equal((1, 220m), (customerReport.PaidOrders, customerReport.Captured));
        var overview = await finance.Overview(period, ct);
        Assert.Equal(overview.Totals.Captured, overview.Periods.Sum(row => row.Captured));
        Assert.Equal(overview.Totals.Refunded, overview.Periods.Sum(row => row.Refunded));
        Assert.Equal(overview.Totals.Captured - overview.Totals.Refunded, overview.Totals.NetReceipts);

    }
}
