namespace GlowBeauty.Models;
public enum UserRole { Admin = 1, BackofficeUser = 2, Customer = 3 }
public static class DemoAccess
{
    private static readonly HashSet<string> AdminOnly = new(StringComparer.OrdinalIgnoreCase)
    { "backoffice-users", "payments", "reports", "sales-reports", "product-reports", "inventory-reports", "customer-reports", "settings", "seo-settings", "payment-settings", "shipping-settings", "tax-settings", "notification-settings", "activity-logs" };
    public static bool IsStaff(UserRole? role) => role is UserRole.Admin or UserRole.BackofficeUser;
    public static bool CanAccess(UserRole? role, string? section) =>
        role == UserRole.Admin || (role == UserRole.BackofficeUser && !AdminOnly.Contains(section ?? ""));
}
