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
 protected Product? Product=>Catalog.Products.FirstOrDefault(x=>x.Id==Id);
 protected string FilterCategory="",FilterBrand="",Sort="featured",Pin="",Coupon="",FullName="",Phone="",Street="",City="",Address="",Payment="Cash on delivery (demo)"; protected int MaxPrice=2000,Qty=1;protected bool CouponApplied;
 private string _message="";
 protected bool BagMessage {get;private set;}
 protected string Message {get=>_message;set{_message=value;BagMessage=false;}}
 protected void DismissMessage()=>Message="";
 protected readonly string[] PaymentMethods=["Cash on delivery (demo)","UPI (demo)","Card (demo)"];
 protected override void OnParametersSet(){FilterCategory=CategoryName??Category??"";FilterBrand=Brand??"";Message="";FullName=Shop.Name;Phone=Shop.Phone;Qty=1;}
 protected IEnumerable<Product> Items {get{IEnumerable<Product> x=Catalog.Products;if(Page=="wishlist")x=x.Where(p=>Shop.Wishes.Contains(p.Id));if(Page=="search"&&!string.IsNullOrWhiteSpace(Q))x=x.Where(p=>$"{p.Brand} {p.Name} {p.Category} {p.Concern}".Contains(Q,StringComparison.OrdinalIgnoreCase));if(Collection=="new")x=x.Where(p=>p.Badge=="New");x=x.Where(p=>(FilterCategory==""||p.Category==FilterCategory)&&(FilterBrand==""||p.Brand==FilterBrand)&&p.Price<=MaxPrice);return Sort switch{"low"=>x.OrderBy(p=>p.Price),"high"=>x.OrderByDescending(p=>p.Price),"rating"=>x.OrderByDescending(p=>p.Rating),_=>x};}}
 protected void Reset(){FilterCategory="";FilterBrand="";MaxPrice=2000;Sort="featured";}
 protected void Wish(Product p){Shop.Wish(p);Message=Shop.Wishes.Contains(p.Id)?"Saved to wishlist":"Removed from wishlist";}
 protected void Add(Product p){Shop.Add(p);Message=$"{p.Name} added to bag";BagMessage=true;}
 protected void AddMany(Product p){Shop.Change(p.Id,Qty);Message=$"{Qty} item(s) added to bag";BagMessage=true;}
 protected void View(Product p)=>Nav.NavigateTo($"/product/{p.Id}");
 protected void Remove(int id)=>Shop.Cart.Remove(id);
 protected void CheckPin()=>Message=Pin.Length==6&&Pin.All(char.IsAsciiDigit)?"PIN accepted for demo. Delivery availability is not verified.":"Enter a valid six-digit PIN.";
 protected int Shipping=>Shop.Total>=999||Shop.Total==0?0:49;protected int Discount=>CouponApplied?Shop.Total/10:0;protected int GrandTotal=>Shop.Total+Shipping-Discount;
 protected void ApplyCoupon(){CouponApplied=Coupon.Trim().Equals("GLOW10",StringComparison.OrdinalIgnoreCase);Message=CouponApplied?"Demo coupon applied":"Invalid demo coupon";}
 protected void Place(){if(Shop.Count==0)return;if(!PaymentMethods.Contains(Payment)){Message="Select a payment method.";return;}var o=Shop.Place(GrandTotal);Nav.NavigateTo($"/order-success/{o.Id}");}

}
