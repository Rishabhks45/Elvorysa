using Elvorysa.Contracts;
namespace Elvorysa.WebServer.Models;

public static class StaffAccess
{
    private static readonly HashSet<string> AdminOnly = new(StringComparer.OrdinalIgnoreCase)
    { "loyalty", "gift-cards", "invoices", "coupons", "promotions", "product-bundles", "reviews", "abandoned-carts", "media-library", "banners", "homepage-builder", "collections", "customers", "backoffice-users", "payments", "refunds", "reports", "sales-reports", "product-reports", "inventory-reports", "customer-reports", "settings", "seo-settings", "payment-settings", "shipping-settings", "tax-settings", "notification-settings", "activity-logs" };
    public static bool IsStaff(UserRole? role) => role is UserRole.Admin or UserRole.BackofficeUser;
    public static bool CanAccess(UserRole? role, string? section) =>
        role == UserRole.Admin || (role == UserRole.BackofficeUser && !AdminOnly.Contains(section ?? ""));
}
