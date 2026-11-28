namespace GlowBeauty.Models;
public record PortalSection(string Key,string Label,string Description,string[] Columns,string[][] Rows,string Action);
public sealed class PortalState
{
 public Dictionary<string,List<string[]>> Rows {get;} = new();
 public List<string[]> Get(string key,PortalSection section){if(!Rows.TryGetValue(key,out var rows)){rows=section.Rows.Select(x=>x.ToArray()).ToList();Rows[key]=rows;}return rows;}
}
public static class PortalData
{
 private static readonly PortalSection[] Core=[
 new("products","Products","Manage your beauty catalogue and pricing.",["Product","Category","Price","Stock","Status"],[["Vitamin C Serum","Skin","₹699","124","Active"],["Velvet Lip Color","Makeup","₹499","36","Draft"],["Barrier Cream","Skin","₹849","8","Active"]],"Add product"),
 new("inventory","Inventory","Monitor stock and update availability.",["SKU","Product","Available","Reserved","Status"],[["GL-001","Vitamin C Serum","124","12","In stock"],["GL-002","Velvet Lip Color","36","5","In stock"],["GL-003","Barrier Cream","8","2","Low stock"]],"Add stock record"),
 new("orders","Orders","Review and fulfil customer orders.",["Order ID","Customer","Amount","Date","Status"],[["GL1001","Ananya S.","₹699","20 Nov 2026","Delivered"],["GL1002","Meera K.","₹1,348","24 Nov 2026","Processing"],["GL1003","Riya P.","₹499","26 Nov 2026","Pending"]],""),
 new("returns","Returns","Review product return requests.",["Request ID","Order","Reason","Amount","Status"],[["RT-101","GL1001","Damaged item","₹699","Pending"],["RT-102","GL1002","Wrong item","₹499","Approved"]],""),
 new("earnings","Earnings & payouts","Review sales, commissions and settlements.",["Settlement","Period","Gross sales","Net payout","Status"],[["PAY-101","1–15 Nov","₹42,500","₹38,250","Paid"],["PAY-102","16–30 Nov","₹36,200","₹32,580","Pending"]],""),
 new("reviews","Reviews","Read and manage product feedback.",["Customer","Product","Rating","Comment","Status"],[["Ananya S.","Vitamin C Serum","5/5","Love the texture","Published"],["Meera K.","Barrier Cream","4/5","Good packaging","Published"]],""),
 new("settings","Store settings","Update your store profile and business preferences.",["Store name","Email","Phone","Location","Status"],[["GLOW LAB","vendor@example.com","9000000000","Delhi","Active"]],"")];
 public static readonly PortalSection[] Admin=[
 new("customers","Customers","Manage registered shoppers.",["Customer","Email","Orders","Joined","Status"],[["Ananya Sharma","ananya@example.com","12","12 Nov 2026","Active"],["Meera Kapoor","meera@example.com","4","18 Nov 2026","Active"]],"Add customer"),
 Core[0],Core[1], new("categories","Categories","Organize nested store categories.",["Category","Slug","Products","Display order","Status"],Catalog.Categories.Select((c,i)=>new[]{c.Name,c.Name.ToLowerInvariant().Replace(" ","-"),"12",(i+1).ToString(),"Active"}).ToArray(),"Add category"),
 new("brands","Brands","Manage featured beauty brands.",["Brand","Slug","Products","Featured","Status"],Catalog.Products.Select(x=>x.Brand).Distinct().Select(x=>new[]{x,x.ToLowerInvariant().Replace(" ","-"),"8","Yes","Active"}).ToArray(),"Add brand"),Core[2],Core[3],
 new("banners","Banners","Manage storefront hero campaigns.",["Campaign","Placement","Start date","End date","Status"],[["All-time favourites","Homepage hero","20 Nov","30 Nov","Active"],["The skin edit","Homepage hero","1 Dec","15 Dec","Scheduled"]],"Add banner"),
 new("coupons","Coupons","Configure promotional discounts.",["Code","Discount","Minimum spend","Expiry","Status"],[["GLOW10","10%","₹0","30 Dec","Active"],["BEAUTY20","20%","₹999","15 Dec","Draft"]],"Add coupon"),
 new("promotions","Promotions","Manage featured offers and collections.",["Campaign","Category","Discount","Placement","Status"],[["Winter skincare","Skin","25%","Homepage","Active"],["Makeup edit","Makeup","15%","Offers","Scheduled"]],"Add promotion"),Core[5],
 new("reports","Reports","Explore sample store performance.",["Report","Period","Orders","Revenue","Status"],[["Sales overview","November","1,284","₹8,42,500","Ready"],["Product performance","November","842","₹5,62,000","Ready"]],""),
 new("settings","Settings","Configure the store profile.",["Business name","Email","Currency","Timezone","Status"],[["GLOW Beauty","admin@example.com","INR","Asia/Kolkata","Active"]],""),
 new("attributes","Attributes","Configure dynamic product attributes.",["Name","Code","Input type","Status"],[["Shade","shade","Color Picker","Active"],["Volume","volume","Measurement","Active"],["SPF","spf","Number","Active"]],"Add attribute"),
 new("attribute-values","Attribute values","Maintain reusable attribute options.",["Attribute","Value","Display order","Status"],[["Shade","Rose","1","Active"],["Volume","50 ml","1","Active"]],"Add value"),
 new("category-attributes","Category attribute mapping","Associate product types with specifications and variant axes.",["Product type","Attribute","Required","Variant","Filterable","Status"],[["Lipstick","Shade","Yes","Yes","Yes","Active"],["Sunscreen","SPF","Yes","No","Yes","Active"]],"Add mapping"),
 new("collections","Collections","Manage curated product collections.",["Collection","Products","Status"],[["Winter skincare","12","Active"]],"Add collection"),
 new("product-bundles","Product bundles","Manage beauty kits.",["Bundle","Price","Status"],[["Everyday essentials","₹999","Draft"]],"Add bundle"),
 new("media-library","Media library","Demo media records; actual uploads pending.",["Name","Type","Status"],[["hero-skin.svg","Image","Active"]],"Add media record"),
 new("stock-transactions","Stock transactions","Sample quantity movement history.",["SKU","Movement","Quantity","Status"],[["GL-001","Restock","+30","Completed"]],""),
 new("low-stock","Low stock alerts","Illustrative quantity-based stock alerts.",["SKU","Product","Available","Status"],[["GL-003","Barrier Cream","8","Low stock"]],""),
 new("payments","Payments","Illustrative payments only.",["Payment","Method","Amount","Status"],[["PM-1001","UPI","₹699","Paid"]],""),
 new("shipping","Shipping","Illustrative shipments.",["Order","Courier","Tracking","Status"],[["GL1001","Demo courier","TRACK001","Delivered"]],""),
 new("invoices","GST invoices","Invoice preview records.",["Invoice","Order","Amount","Status"],[["INV-1001","GL1001","₹699","Demo"]],""),
 new("abandoned-carts","Abandoned carts","Sample abandoned checkout records.",["Cart","Items","Value","Status"],[["CART-01","2","₹1,198","Open"]],""),
 new("homepage-builder","Homepage builder","Demo section metadata; storefront wiring pending.",["Section","Display order","Status"],[["Hero banners","1","Active"],["Shop by category","2","Active"],["Bestsellers","3","Active"]],"Add section"),
 new("loyalty","Loyalty points","Demo reward rules.",["Rule","Points","Status"],[["Purchase","10","Active"]],"Add rule"),
 new("gift-cards","Gift cards","Demo vouchers.",["Code","Amount","Status"],[["GIFT-DEMO","₹500","Draft"]],"Add card"),
 new("backoffice-users","Backoffice users","Demo staff records.",["Name","Email","Role","Status"],[["Backoffice User","backoffice@glowbeauty.com","BackofficeUser","Active"]],"Add staff"),
 new("sales-reports","Sales reports","Illustrative report records.",["Report","Period","Status"],[["sales overview","November","Demo"]],""),
 new("product-reports","Product reports","Illustrative report records.",["Report","Period","Status"],[["product overview","November","Demo"]],""),
 new("inventory-reports","Inventory reports","Illustrative report records.",["Report","Period","Status"],[["inventory overview","November","Demo"]],""),
 new("customer-reports","Customer reports","Illustrative report records.",["Report","Period","Status"],[["customer overview","November","Demo"]],""),
 new("seo-settings","Seo settings","Demo configuration.",["Setting","Value","Status"],[["seo configuration","Not connected","Draft"]],"Add setting"),
 new("payment-settings","Payment settings","Demo configuration.",["Setting","Value","Status"],[["payment configuration","Not connected","Draft"]],"Add setting"),
 new("shipping-settings","Shipping settings","Demo configuration.",["Setting","Value","Status"],[["shipping configuration","Not connected","Draft"]],"Add setting"),
 new("tax-settings","Tax settings","Demo configuration.",["Setting","Value","Status"],[["tax configuration","Not connected","Draft"]],"Add setting"),
 new("notification-settings","Notification settings","Demo configuration.",["Setting","Value","Status"],[["notification configuration","Not connected","Draft"]],"Add setting"),
 new("activity-logs","Activity logs","Illustrative activity records.",["Action","User","Status"],[["Updated product","Demo Admin","Sample"]],"")];
}
