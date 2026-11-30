namespace Elvorysa.WebServer.Models;

// Static navigation metadata, not business records.
public sealed record AdminModule(string Key,string Label);
public static class AdminNavigation
{
    public static readonly AdminModule[] Modules =
    [
        new("products", "Products"),
        new("categories", "Categories"),
        new("brands", "Brands"),
        new("attributes", "Attributes"),
        new("attribute-values", "Attribute values"),
        new("category-attributes", "Category attribute mapping"),
        new("collections", "Collections"),
        new("product-bundles", "Product bundles"),
        new("media-library", "Media library"),
        new("inventory", "Inventory"),
        new("stock-transactions", "Stock transactions"),
        new("low-stock", "Low stock alerts"),
        new("orders", "Orders"),
        new("returns", "Returns"),
        new("payments", "Payments"),
        new("refunds", "Refunds"),
        new("shipping", "Shipping"),
        new("invoices", "GST invoices"),
        new("abandoned-carts", "Abandoned carts"),
        new("homepage-builder", "Homepage builder"),
        new("banners", "Banners"),
        new("coupons", "Coupons"),
        new("promotions", "Promotions"),
        new("reviews", "Reviews"),
        new("loyalty", "Loyalty points"),
        new("gift-cards", "Gift cards"),
        new("customers", "Customers"),
        new("backoffice-users", "Backoffice users"),
        new("reports", "Reports"),
        new("sales-reports", "Sales reports"),
        new("product-reports", "Product reports"),
        new("inventory-reports", "Inventory valuation"),
        new("customer-reports", "Customer reports"),
        new("settings", "Settings"),
        new("seo-settings", "SEO settings"),
        new("payment-settings", "Payment settings"),
        new("shipping-settings", "Shipping settings"),
        new("tax-settings", "Tax settings"),
        new("notification-settings", "Notification settings"),
        new("activity-logs", "Activity logs"),
    ];
}
