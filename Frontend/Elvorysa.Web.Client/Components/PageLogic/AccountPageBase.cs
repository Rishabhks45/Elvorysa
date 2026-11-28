using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;
using GlowBeauty.Models;

namespace GlowBeauty.Components.PageLogic;

public abstract class AccountPageBase : ComponentBase
{
    [Inject] protected ShopState Shop { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;

 protected string? Section=>Nav.ToBaseRelativePath(Nav.Uri).Split('?')[0].TrimEnd('/').Split('/').ElementAtOrDefault(1); [Parameter] public string? OrderId{get;set;}
 protected string Page=>Nav.ToBaseRelativePath(Nav.Uri).Split('?')[0].Split('/')[0];protected bool IsAuth=>Page is "login" or "register" or "forgot-password" or "reset-password";
 protected string Title=>Page switch{"login"=>"Sign in","register"=>"Create account","forgot-password"=>"Forgot password","reset-password"=>"Reset password","account"=>OrderId!=null?"Order details":Section switch{"orders"=>"My orders","addresses"=>"Saved addresses",_=>"My account"},"track-order"=>"Track order","returns"=>"Returns & refunds","help"=>"Help centre","about"=>"About us","privacy"=>"Privacy policy",_=>"Terms & conditions"};
 protected string Name="",Email="",Phone="",Password="",Address="",Notice="",Lookup="",Reason="Product / order query",Description="";protected bool ResetReady;protected DemoOrder? Tracked;
 protected readonly (string Label,string Path)[] AccountLinks=[("Profile","/account"),("My orders","/account/orders"),("Saved addresses","/account/addresses"),("Wishlist","/wishlist"),("Compare products","/compare"),("Wallet & rewards","/account/rewards"),("Returns & refunds","/returns")];protected readonly string[] Steps=["Confirmed","Packed","Shipped","Delivered"];
 protected readonly (string Q,string A)[] Faqs=[("How do I track an order?","Use the order number from your account. This prototype uses demo orders."),("How do I request a return?","Open the returns page and choose an order. No real request is sent."),("Which payment methods are available?","Checkout shows UPI, card and cash on delivery as UI examples.")];
 protected override void OnParametersSet(){Name=Page=="register"?"":Shop.Name;Email=IsAuth?"":Shop.Email;Phone=Shop.Phone;Password="";Notice="";Tracked=null;ResetReady=false;}
 protected void SubmitAuth()
 {
     if(Page=="forgot-password"){Password="";ResetReady=true;Notice="Demo reset link available below. No email sent.";return;}
     if(Page=="reset-password"){Password="";Nav.NavigateTo("/login");return;}
     var email=Email.Trim().ToLowerInvariant();
     var role=UserRole.Customer;
     if(Page=="login" && (email=="admin@glowbeauty.com" || email=="backoffice@glowbeauty.com"))
     {
         var expected=email.StartsWith("admin")?"Admin@123":"Backoffice@123";
         if(Password!=expected){Password="";Notice="Invalid demo staff credentials.";return;}
         role=email.StartsWith("admin")?UserRole.Admin:UserRole.BackofficeUser;
     }
     if(Page=="register" && (email=="admin@glowbeauty.com" || email=="backoffice@glowbeauty.com"))
     {Password="";Notice="This email is reserved for a demo staff account.";return;}
     Password="";Shop.UseWallet=Shop.UsePoints=false;Shop.SignedIn=true;Shop.Role=role;Shop.Email=Email;
     Shop.Name=role==UserRole.Admin?"Administrator":role==UserRole.BackofficeUser?"Backoffice User":Page=="register"?Name:"Demo Customer";
     Nav.NavigateTo(DemoAccess.IsStaff(role)?"/admin/dashboard":"/");
 }
 protected void SaveProfile(){Shop.Name=Name;Shop.Email=Email;Shop.Phone=Phone;Notice="Profile updated for this demo session.";}
 protected void AddAddress(){if(!string.IsNullOrWhiteSpace(Address)){Shop.Addresses.Add(Address.Trim());Address="";Notice="Address added.";}}
 protected void SignOut(){Shop.SignedIn=false;Shop.Role=null;Shop.UseWallet=Shop.UsePoints=false;Nav.NavigateTo("/login");}
 protected void Track(){Tracked=Shop.Orders.FirstOrDefault(x=>x.Id.Equals(Lookup.Trim().TrimStart('#'),StringComparison.OrdinalIgnoreCase));Notice=Tracked is null?"Demo order not found.":"";}
 protected void SendRequest(){Notice="Demo request submitted locally. No ticket or email was sent.";Description="";}

}
