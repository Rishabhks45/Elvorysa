using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence;

public sealed class ElvorysaDbContext(DbContextOptions<ElvorysaDbContext> options) : DbContext(options)
{
    public DbSet<Elvorysa.Domain.Identity.User> Users => Set<Elvorysa.Domain.Identity.User>();
    public DbSet<Elvorysa.Domain.Identity.UserAddress> UserAddresses => Set<Elvorysa.Domain.Identity.UserAddress>();
    public DbSet<Elvorysa.Domain.Identity.RefreshToken> RefreshTokens => Set<Elvorysa.Domain.Identity.RefreshToken>();
    public DbSet<Elvorysa.Domain.Identity.PasswordResetToken> PasswordResetTokens => Set<Elvorysa.Domain.Identity.PasswordResetToken>();
    public DbSet<Elvorysa.Domain.Identity.UserActivityLog> UserActivityLogs => Set<Elvorysa.Domain.Identity.UserActivityLog>();
    public DbSet<Elvorysa.Domain.Catalog.Category> Categories => Set<Elvorysa.Domain.Catalog.Category>();
    public DbSet<Elvorysa.Domain.Catalog.Brand> Brands => Set<Elvorysa.Domain.Catalog.Brand>();
    public DbSet<Elvorysa.Domain.Catalog.AttributeDefinition> Attributes => Set<Elvorysa.Domain.Catalog.AttributeDefinition>();
    public DbSet<Elvorysa.Domain.Catalog.AttributeValue> AttributeValues => Set<Elvorysa.Domain.Catalog.AttributeValue>();
    public DbSet<Elvorysa.Domain.Catalog.CategoryAttribute> CategoryAttributes => Set<Elvorysa.Domain.Catalog.CategoryAttribute>();
    public DbSet<Elvorysa.Domain.Catalog.Product> Products => Set<Elvorysa.Domain.Catalog.Product>();
    public DbSet<Elvorysa.Domain.Catalog.ProductCategory> ProductCategories => Set<Elvorysa.Domain.Catalog.ProductCategory>();
    public DbSet<Elvorysa.Domain.Catalog.ProductAttribute> ProductAttributes => Set<Elvorysa.Domain.Catalog.ProductAttribute>();
    public DbSet<Elvorysa.Domain.Catalog.ProductVariant> ProductVariants => Set<Elvorysa.Domain.Catalog.ProductVariant>();
    public DbSet<Elvorysa.Domain.Catalog.ProductVariantAttribute> ProductVariantAttributes => Set<Elvorysa.Domain.Catalog.ProductVariantAttribute>();
    public DbSet<Elvorysa.Domain.Catalog.ProductImage> ProductImages => Set<Elvorysa.Domain.Catalog.ProductImage>();
    public DbSet<Elvorysa.Domain.Catalog.Inventory> Inventory => Set<Elvorysa.Domain.Catalog.Inventory>();
    public DbSet<Elvorysa.Domain.Inventory.InventoryTransaction> InventoryTransactions => Set<Elvorysa.Domain.Inventory.InventoryTransaction>();
    public DbSet<Elvorysa.Domain.Shopping.Cart> Carts => Set<Elvorysa.Domain.Shopping.Cart>();
    public DbSet<Elvorysa.Domain.Shopping.CartItem> CartItems => Set<Elvorysa.Domain.Shopping.CartItem>();
    public DbSet<Elvorysa.Domain.Shopping.Wishlist> Wishlists => Set<Elvorysa.Domain.Shopping.Wishlist>();
    public DbSet<Elvorysa.Domain.Shopping.RecentlyViewedProduct> RecentlyViewedProducts => Set<Elvorysa.Domain.Shopping.RecentlyViewedProduct>();
    public DbSet<Elvorysa.Domain.Shopping.ProductComparison> ProductComparisons => Set<Elvorysa.Domain.Shopping.ProductComparison>();
    public DbSet<Elvorysa.Domain.Shopping.ProductReview> ProductReviews => Set<Elvorysa.Domain.Shopping.ProductReview>();
    public DbSet<Elvorysa.Domain.Shopping.ProductReviewImage> ProductReviewImages => Set<Elvorysa.Domain.Shopping.ProductReviewImage>();
    public DbSet<Elvorysa.Domain.Orders.Order> Orders => Set<Elvorysa.Domain.Orders.Order>();
    public DbSet<Elvorysa.Domain.Orders.OrderItem> OrderItems => Set<Elvorysa.Domain.Orders.OrderItem>();
    public DbSet<Elvorysa.Domain.Orders.OrderAddress> OrderAddresses => Set<Elvorysa.Domain.Orders.OrderAddress>();
    public DbSet<Elvorysa.Domain.Orders.OrderStatusHistory> OrderStatusHistory => Set<Elvorysa.Domain.Orders.OrderStatusHistory>();
    public DbSet<Elvorysa.Domain.Orders.OrderNote> OrderNotes => Set<Elvorysa.Domain.Orders.OrderNote>();
    public DbSet<Elvorysa.Domain.Fulfillment.Payment> Payments => Set<Elvorysa.Domain.Fulfillment.Payment>();
    public DbSet<Elvorysa.Domain.Fulfillment.PaymentTransaction> PaymentTransactions => Set<Elvorysa.Domain.Fulfillment.PaymentTransaction>();
    public DbSet<Elvorysa.Domain.Fulfillment.Shipment> Shipments => Set<Elvorysa.Domain.Fulfillment.Shipment>();
    public DbSet<Elvorysa.Domain.Fulfillment.ShipmentItem> ShipmentItems => Set<Elvorysa.Domain.Fulfillment.ShipmentItem>();
    public DbSet<Elvorysa.Domain.Fulfillment.ShipmentTrackingHistory> ShipmentTrackingHistory => Set<Elvorysa.Domain.Fulfillment.ShipmentTrackingHistory>();
    public DbSet<Elvorysa.Domain.Fulfillment.Invoice> Invoices => Set<Elvorysa.Domain.Fulfillment.Invoice>();
    public DbSet<Elvorysa.Domain.Returns.ReturnRequest> ReturnRequests => Set<Elvorysa.Domain.Returns.ReturnRequest>();
    public DbSet<Elvorysa.Domain.Returns.ReturnItem> ReturnItems => Set<Elvorysa.Domain.Returns.ReturnItem>();
    public DbSet<Elvorysa.Domain.Returns.ReturnImage> ReturnImages => Set<Elvorysa.Domain.Returns.ReturnImage>();
    public DbSet<Elvorysa.Domain.Returns.Refund> Refunds => Set<Elvorysa.Domain.Returns.Refund>();
    public DbSet<Elvorysa.Domain.Marketing.Coupon> Coupons => Set<Elvorysa.Domain.Marketing.Coupon>();
    public DbSet<Elvorysa.Domain.Marketing.CouponProduct> CouponProducts => Set<Elvorysa.Domain.Marketing.CouponProduct>();
    public DbSet<Elvorysa.Domain.Marketing.CouponCategory> CouponCategories => Set<Elvorysa.Domain.Marketing.CouponCategory>();
    public DbSet<Elvorysa.Domain.Marketing.CouponUsage> CouponUsages => Set<Elvorysa.Domain.Marketing.CouponUsage>();
    public DbSet<Elvorysa.Domain.Marketing.Collection> Collections => Set<Elvorysa.Domain.Marketing.Collection>();
    public DbSet<Elvorysa.Domain.Marketing.CollectionProduct> CollectionProducts => Set<Elvorysa.Domain.Marketing.CollectionProduct>();
    public DbSet<Elvorysa.Domain.Marketing.ProductBundle> ProductBundles => Set<Elvorysa.Domain.Marketing.ProductBundle>();
    public DbSet<Elvorysa.Domain.Marketing.ProductBundleItem> ProductBundleItems => Set<Elvorysa.Domain.Marketing.ProductBundleItem>();
    public DbSet<Elvorysa.Domain.Content.HomepageSection> HomepageSections => Set<Elvorysa.Domain.Content.HomepageSection>();
    public DbSet<Elvorysa.Domain.Content.HomepageSectionItem> HomepageSectionItems => Set<Elvorysa.Domain.Content.HomepageSectionItem>();
    public DbSet<Elvorysa.Domain.Content.Banner> Banners => Set<Elvorysa.Domain.Content.Banner>();
    public DbSet<Elvorysa.Domain.Content.MediaFile> MediaFiles => Set<Elvorysa.Domain.Content.MediaFile>();
    public DbSet<Elvorysa.Domain.Rewards.Wallet> Wallets => Set<Elvorysa.Domain.Rewards.Wallet>();
    public DbSet<Elvorysa.Domain.Rewards.WalletTransaction> WalletTransactions => Set<Elvorysa.Domain.Rewards.WalletTransaction>();
    public DbSet<Elvorysa.Domain.Rewards.LoyaltyAccount> LoyaltyAccounts => Set<Elvorysa.Domain.Rewards.LoyaltyAccount>();
    public DbSet<Elvorysa.Domain.Rewards.LoyaltyTransaction> LoyaltyTransactions => Set<Elvorysa.Domain.Rewards.LoyaltyTransaction>();
    public DbSet<Elvorysa.Domain.Rewards.GiftCard> GiftCards => Set<Elvorysa.Domain.Rewards.GiftCard>();
    public DbSet<Elvorysa.Domain.Rewards.GiftCardTransaction> GiftCardTransactions => Set<Elvorysa.Domain.Rewards.GiftCardTransaction>();
    public DbSet<Elvorysa.Domain.Settings.Setting> Settings => Set<Elvorysa.Domain.Settings.Setting>();
    public DbSet<Elvorysa.Domain.Settings.TaxRate> TaxRates => Set<Elvorysa.Domain.Settings.TaxRate>();
    public DbSet<Elvorysa.Domain.Settings.ShippingMethod> ShippingMethods => Set<Elvorysa.Domain.Settings.ShippingMethod>();
    public DbSet<Elvorysa.Domain.Settings.NotificationTemplate> NotificationTemplates => Set<Elvorysa.Domain.Settings.NotificationTemplate>();
    public DbSet<Elvorysa.Domain.Settings.Notification> Notifications => Set<Elvorysa.Domain.Settings.Notification>();

    public DbSet<Elvorysa.Domain.Settings.PaymentGatewayConfiguration> PaymentGatewayConfigurations => Set<Elvorysa.Domain.Settings.PaymentGatewayConfiguration>();

    public DbSet<Elvorysa.Domain.Fulfillment.PaymentWebhookEvent> PaymentWebhookEvents => Set<Elvorysa.Domain.Fulfillment.PaymentWebhookEvent>();

    public DbSet<Elvorysa.Domain.Settings.EmailOutbox> EmailOutbox => Set<Elvorysa.Domain.Settings.EmailOutbox>();

    public DbSet<Elvorysa.Domain.Rewards.LoyaltyPointLot> LoyaltyPointLots => Set<Elvorysa.Domain.Rewards.LoyaltyPointLot>();
    public DbSet<Elvorysa.Domain.Fulfillment.GstCreditNote> GstCreditNotes => Set<Elvorysa.Domain.Fulfillment.GstCreditNote>();
    public DbSet<Elvorysa.Domain.Settings.PushDevice> PushDevices => Set<Elvorysa.Domain.Settings.PushDevice>();
    public DbSet<Elvorysa.Domain.Settings.PushDelivery> PushDeliveries => Set<Elvorysa.Domain.Settings.PushDelivery>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        ElvorysaModel.Configure(b);
        PaymentGatewayModel.Configure(b);
        WebhookModel.Configure(b);
        b.Entity<Elvorysa.Domain.Orders.Order>().Property(x=>x.GstSellerSnapshot).HasColumnName("gst_seller_snapshot").HasColumnType("jsonb");
        b.Entity<Elvorysa.Domain.Orders.OrderItem>().Property(x=>x.HsnSnapshot).HasColumnName("hsn_snapshot").HasColumnType("character varying(20)").HasMaxLength(20);
        Migrations.EmailNotificationSchemaModel.Configure(b);
        Migrations.PromotionSchemaModel.Configure(b);
        Migrations.RewardTenderSchemaModel.Configure(b);
        Migrations.RewardLifecycleSchemaModel.Configure(b);
        Migrations.LoyaltyLotsSchemaModel.Configure(b);
        Migrations.CreditNoteSchemaModel.Configure(b);
        Migrations.ReturnWindowSchemaModel.Configure(b);
        Migrations.CancellationReviewSchemaModel.Configure(b);
        Migrations.PushSchemaModel.Configure(b);
    }
}
