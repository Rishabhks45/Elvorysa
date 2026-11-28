namespace GlowBeauty.Models;
public record PortalSection(string Key,string Label,string Description,string[] Columns,string[][] Rows,string Action);
public sealed class PortalState
{
 public Dictionary<string,List<string[]>> Rows {get;} = new();
 public List<string[]> Get(string key,PortalSection section){if(!Rows.TryGetValue(key,out var rows)){rows=section.Rows.Select(x=>x.ToArray()).ToList();Rows[key]=rows;}return rows;}
}
public static class PortalData
{
 public static readonly PortalSection[] Vendor=[
 new("products","Products","Manage your beauty catalogue and pricing.",["Product","Category","Price","Stock","Status"],[["Vitamin C Serum","Skin","₹699","124","Active"],["Velvet Lip Color","Makeup","₹499","36","Draft"],["Barrier Cream","Skin","₹849","8","Active"]],"Add product"),
 new("inventory","Inventory","Monitor stock and update availability.",["SKU","Product","Available","Reserved","Status"],[["GL-001","Vitamin C Serum","124","12","In stock"],["GL-002","Velvet Lip Color","36","5","In stock"],["GL-003","Barrier Cream","8","2","Low stock"]],"Add stock record"),
 new("orders","Orders","Review and fulfil customer orders.",["Order ID","Customer","Amount","Date","Status"],[["GL1001","Ananya S.","₹699","20 Nov 2026","Delivered"],["GL1002","Meera K.","₹1,348","24 Nov 2026","Processing"],["GL1003","Riya P.","₹499","26 Nov 2026","Pending"]],""),
 new("returns","Returns","Review product return requests.",["Request ID","Order","Reason","Amount","Status"],[["RT-101","GL1001","Damaged item","₹699","Pending"],["RT-102","GL1002","Wrong item","₹499","Approved"]],""),
 new("earnings","Earnings & payouts","Review sales, commissions and settlements.",["Settlement","Period","Gross sales","Net payout","Status"],[["PAY-101","1–15 Nov","₹42,500","₹38,250","Paid"],["PAY-102","16–30 Nov","₹36,200","₹32,580","Pending"]],""),
 new("reviews","Reviews","Read and manage product feedback.",["Customer","Product","Rating","Comment","Status"],[["Ananya S.","Vitamin C Serum","5/5","Love the texture","Published"],["Meera K.","Barrier Cream","4/5","Good packaging","Published"]],""),
 new("settings","Store settings","Update your store profile and business preferences.",["Store name","Email","Phone","Location","Status"],[["GLOW LAB","vendor@example.com","9000000000","Delhi","Active"]],"")];
 public static readonly PortalSection[] Admin=[
 new("customers","Customers","Manage registered shoppers.",["Customer","Email","Orders","Joined","Status"],[["Ananya Sharma","ananya@example.com","12","12 Nov 2026","Active"],["Meera Kapoor","meera@example.com","4","18 Nov 2026","Active"]],"Add customer"),
 new("vendors","Vendors","Review sellers and approval requests.",["Store","Owner","Products","Email","Status"],[["GLOW LAB","A. Sharma","24","vendor@example.com","Approved"],["ROSE & CO.","M. Kapoor","16","rose@example.com","Pending"],["BOTANICA","R. Patel","9","botanica@example.com","Approved"]],"Add vendor"),
 Vendor[0], new("categories","Categories","Organize marketplace departments.",["Category","Slug","Products","Display order","Status"],Catalog.Categories.Select((c,i)=>new[]{c.Name,c.Name.ToLowerInvariant().Replace(" ","-"),"12",(i+1).ToString(),"Active"}).ToArray(),"Add category"),
 new("brands","Brands","Manage featured and approved brands.",["Brand","Slug","Products","Featured","Status"],Catalog.Products.Select(x=>x.Brand).Distinct().Select(x=>new[]{x,x.ToLowerInvariant().Replace(" ","-"),"8","Yes","Active"}).ToArray(),"Add brand"),Vendor[2],Vendor[3],
 new("banners","Banners","Manage storefront hero campaigns.",["Campaign","Placement","Start date","End date","Status"],[["All-time favourites","Homepage hero","20 Nov","30 Nov","Active"],["The skin edit","Homepage hero","1 Dec","15 Dec","Scheduled"]],"Add banner"),
 new("coupons","Coupons","Configure promotional discounts.",["Code","Discount","Minimum spend","Expiry","Status"],[["GLOW10","10%","₹0","30 Dec","Active"],["BEAUTY20","20%","₹999","15 Dec","Draft"]],"Add coupon"),
 new("promotions","Promotions","Manage featured offers and collections.",["Campaign","Category","Discount","Placement","Status"],[["Winter skincare","Skin","25%","Homepage","Active"],["Makeup edit","Makeup","15%","Offers","Scheduled"]],"Add promotion"),Vendor[5],Vendor[4],
 new("reports","Reports","Explore sample marketplace performance.",["Report","Period","Orders","Revenue","Status"],[["Sales overview","November","1,284","₹8,42,500","Ready"],["Vendor performance","November","842","₹5,62,000","Ready"]],""),
 new("settings","Settings","Configure the marketplace profile.",["Business name","Email","Currency","Timezone","Status"],[["GLOW Beauty","admin@example.com","INR","Asia/Kolkata","Active"]],"")];
}
