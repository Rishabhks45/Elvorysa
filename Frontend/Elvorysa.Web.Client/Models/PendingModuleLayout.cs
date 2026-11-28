namespace GlowBeauty.Models;

// Original page structure only; contains no sample business records.
public sealed record PendingModuleLayout(string Key,string Title,string[] Columns,string Action)
{
    public static readonly PendingModuleLayout[] All =
    [
        new("reviews","Reviews",["Customer","Product","Rating","Comment","Status"],""),
        new("customers","Customers",["Customer","Email","Orders","Joined","Status"],"Add customer"),
        new("banners","Banners",["Campaign","Placement","Start date","End date","Status"],"Add banner"),
        new("coupons","Coupons",["Code","Discount","Minimum spend","Expiry","Status"],"Add coupon"),
        new("promotions","Promotions",["Campaign","Category","Discount","Placement","Status"],"Add promotion"),
        new("reports","Reports",["Report","Period","Orders","Revenue","Status"],""),
        new("settings","Settings",["Business name","Email","Currency","Timezone","Status"],""),
        new("collections","Collections",["Collection","Products","Status"],"Add collection"),
        new("product-bundles","Product bundles",["Bundle","Price","Status"],"Add bundle"),
        new("media-library","Media library",["Name","Type","Status"],"Add media record"),
        new("invoices","GST invoices",["Invoice","Order","Amount","Status"],""),
        new("abandoned-carts","Abandoned carts",["Cart","Items","Value","Status"],""),
        new("homepage-builder","Homepage builder",["Section","Display order","Status"],"Add section"),
        new("loyalty","Loyalty points",["Rule","Points","Status"],"Add rule"),
        new("gift-cards","Gift cards",["Code","Amount","Status"],"Add card"),
        new("backoffice-users","Backoffice users",["Name","Email","Role","Status"],"Add staff"),
        new("sales-reports","Sales reports",["Report","Period","Status"],""),
        new("product-reports","Product reports",["Report","Period","Status"],""),
        new("customer-reports","Customer reports",["Report","Period","Status"],""),
        new("seo-settings","Seo settings",["Setting","Value","Status"],"Add setting"),
        new("notification-settings","Notification settings",["Setting","Value","Status"],"Add setting"),
        new("activity-logs","Activity logs",["Action","User","Status"],"")
    ];
}
