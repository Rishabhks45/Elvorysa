using System.Globalization;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;
using GlowBeauty.Models;

namespace GlowBeauty.Components.PageLogic;

public abstract class StorePageBase : ComponentBase
{
    [Inject] protected ShopState Shop { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;

 [Parameter] public string? CategoryName {get;set;}
 [Parameter] public int Id{get;set;} [Parameter] public string? OrderId{get;set;}
 [SupplyParameterFromQuery(Name="category")] public string? Category{get;set;} [SupplyParameterFromQuery(Name="brand")] public string? Brand{get;set;} [SupplyParameterFromQuery(Name="q")] public string? Q{get;set;} [SupplyParameterFromQuery(Name="collection")] public string? Collection{get;set;}
 protected string Page=>Nav.ToBaseRelativePath(Nav.Uri).StartsWith("category/",StringComparison.OrdinalIgnoreCase)?"shop":Nav.ToBaseRelativePath(Nav.Uri).Split('?')[0].Split('/')[0];
 protected string Heading=>Page switch {"shop"=>CategoryName??Category??Brand??(Collection=="new"?"New arrivals":"Shop all beauty"),"search"=>$"Search: {Q}","wishlist"=>"Your wishlist","cart"=>"Shopping bag","checkout"=>"Checkout","brands"=>"Shop by brand","offers"=>"Beauty offers","product"=>Product?.Name??"Product details",_=>"Order confirmed"};
 protected Product? Product=>Shop.Products.FirstOrDefault(x=>x.Id==Id);
 protected Dictionary<int,string> AttributeFilters=new();
 protected IEnumerable<Product> BaseItems=>Shop.Products.Where(p=>Shop.InCategory(p.Id,FilterCategory)&&(FilterBrand==""||p.Brand==FilterBrand));
 protected IEnumerable<CatalogAttribute> FilterAttributes=>Shop.CatalogState.Attributes.Where(a=>a.Active&&BaseItems.Any(p=>Shop.Find(p.Id) is {} item&&Shop.FilterValues(item,a.Id).Any()));
 protected IEnumerable<string> AttributeOptions(int id)=>BaseItems.SelectMany(p=>Shop.Find(p.Id) is {} item?Shop.FilterValues(item,id):Array.Empty<string>()).Distinct().OrderBy(x=>x);
 protected string FilterValue(int id)=>AttributeFilters.GetValueOrDefault(id,"");
 protected void SetAttribute(int id,string value){if(value=="")AttributeFilters.Remove(id);else AttributeFilters[id]=value;}
 protected void SetCategory(string value){FilterCategory=value;AttributeFilters.Clear();}
 protected void SetBrand(string value){FilterBrand=value;AttributeFilters.Clear();}
 protected decimal PriceCeiling=>Math.Max(2000,Shop.ActiveProducts.SelectMany(p=>p.Variants).Select(v=>v.Price).DefaultIfEmpty(0).Max());
 protected string FilterCategory="",FilterBrand="",Sort="featured",Pin="",Coupon="",FullName="",Phone="",Street="",City="",Address="",Payment="Cash on delivery (demo)"; protected decimal MaxPrice=decimal.MaxValue;protected int Qty=1;protected bool CouponApplied {get=>Shop.CouponApplied;set=>Shop.CouponApplied=value;}
 private string _message="";
 protected bool BagMessage {get;private set;}
 protected string Message {get=>_message;set{_message=value;BagMessage=false;}}
 protected void DismissMessage()=>Message="";
 protected readonly string[] PaymentMethods=["Cash on delivery (demo)","UPI (demo)","Card (demo)"];
 protected override void OnParametersSet(){FilterCategory=CategoryName??Category??"";FilterBrand=Brand??"";Message="";FullName=Shop.Name;Phone=Shop.Phone;Qty=1;AttributeFilters.Clear();MaxPrice=PriceCeiling;}
 protected IEnumerable<Product> Items {get{IEnumerable<Product> x=Shop.Products;if(Page=="wishlist")x=x.Where(p=>Shop.Wishes.Contains(p.Id));if(Page=="search"&&!string.IsNullOrWhiteSpace(Q))x=x.Where(p=>Shop.MatchesSearch(p.Id,Q));if(Collection=="new")x=x.Where(p=>p.Badge=="New");x=x.Where(p=>Shop.InCategory(p.Id,FilterCategory)&&(FilterBrand==""||p.Brand==FilterBrand)&&Shop.MatchesFilters(p.Id,AttributeFilters,MaxPrice));return Sort switch{"low"=>x.OrderBy(p=>p.Price),"high"=>x.OrderByDescending(p=>p.Price),"rating"=>x.OrderByDescending(p=>decimal.TryParse(p.Rating,NumberStyles.Number,CultureInfo.InvariantCulture,out var rating)?rating:0),_=>x};}}
 protected void Reset(){FilterCategory="";FilterBrand="";MaxPrice=PriceCeiling;Sort="featured";AttributeFilters.Clear();}
 protected void Wish(Product p){Shop.Wish(p);Message=Shop.Wishes.Contains(p.Id)?"Saved to wishlist":"Removed from wishlist";}
 protected void Add(Product p){var item=Shop.Find(p.Id);if(item is null){Message="Product unavailable.";return;}if(item.Variants.Count!=1||item.Variants[0].Options.Count>0){View(p);return;}AddVariant(p.Id,item.Variants[0].Sku,1);}
 protected void AddVariant(int id,string sku,int quantity){var error=Shop.Add(id,sku,quantity);Message=error??$"{quantity} item(s) added to bag";BagMessage=error is null;}
 protected void AddMany(Product p){var item=Shop.Find(p.Id);if(item is null)return;AddVariant(p.Id,item.Variants[0].Sku,Qty);}
 protected void View(Product p)=>Nav.NavigateTo($"/product/{p.Id}");
 protected void Remove(BagKey key)=>Shop.Cart.Remove(key);
 protected void CheckPin()=>Message=Pin.Length==6&&Pin.All(char.IsAsciiDigit)?"PIN accepted for demo. Delivery availability is not verified.":"Enter a valid six-digit PIN.";
 protected decimal Shipping=>Shop.Shipping;protected decimal Discount=>Shop.Discount;protected decimal GrandTotal=>Shop.GrandTotal;
 protected void ApplyCoupon(){CouponApplied=Coupon.Trim().Equals("GLOW10",StringComparison.OrdinalIgnoreCase);Message=CouponApplied?"Demo coupon applied":"Invalid demo coupon";}
 protected void Place(){if(Shop.Count==0)return;if(string.IsNullOrWhiteSpace(FullName)||Phone.Length!=10||!Phone.All(char.IsAsciiDigit)||(string.IsNullOrWhiteSpace(Address)&&(string.IsNullOrWhiteSpace(Street)||string.IsNullOrWhiteSpace(City)||Pin.Length!=6||!Pin.All(char.IsAsciiDigit)))||(!string.IsNullOrWhiteSpace(Address)&&!Shop.Addresses.Contains(Address))){Message="Enter valid delivery details.";return;}if(!PaymentMethods.Contains(Payment)){Message="Select a payment method.";return;}try{var o=Shop.Place(FullName.Trim(),Phone.Trim(),string.IsNullOrWhiteSpace(Address)?$"{Street.Trim()}, {City.Trim()}, {Pin}":Address,Payment);Nav.NavigateTo($"/order-success/{o.Id}");}catch(InvalidOperationException ex){Message=ex.Message;}}

}
