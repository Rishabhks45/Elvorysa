using Elvorysa.WebServer.Models;
using Elvorysa.WebServer.Services.Shopping;
namespace Elvorysa.WebServer.State;

// One state per Blazor circuit; never share customer data between users.
public sealed class ShoppingState : IDisposable
{
    private readonly IShoppingService service;
    private readonly UiSession session;
    private long cartVersion,wishlistVersion;
    private long ownerVersion=-1;
    private Guid? owner;
    public int BagCount { get; private set; }
    public int WishlistCount { get; private set; }
    public event Action? Changed;
    public ShoppingState(IShoppingService service,UiSession session)
    {
        this.service=service;this.session=session;
        service.Updated+=OnUpdated;
    }
    private void EnsureOwner()
    {
        if(ownerVersion==session.Version&&owner==session.User?.Id)return;
        ownerVersion=session.Version;owner=session.User?.Id;
        ++cartVersion;++wishlistVersion;BagCount=WishlistCount=0;
        Changed?.Invoke();
    }
    private void OnUpdated(ShoppingUpdate update)
    {
        if(!session.Ready||session.Staff||session.User is null||update.Owner!=session.User.Id||update.SessionVersion!=session.Version)return;
        EnsureOwner();
        if(update.Cart is not null){++cartVersion;BagCount=update.Cart.Items.Sum(x=>x.Quantity);}
        if(update.Wishlist is not null){++wishlistVersion;WishlistCount=update.Wishlist.Length;}
        Changed?.Invoke();
    }
    public async Task RefreshAsync()
    {
        if(!session.Ready)return;
        EnsureOwner();
        var cv=++cartVersion;var wv=++wishlistVersion;var sv=session.Version;var id=session.User?.Id;
        int? bag=null,wishlist=null;
        if(session.Staff)bag=wishlist=0;
        else if(id is null)
        {
            wishlist=0;
            try{bag=await service.GetGuestBagCountAsync();}catch{}
        }
        else
        {
            var b=ReadBag();var w=ReadWishlist();
            await Task.WhenAll(b,w);bag=await b;wishlist=await w;
        }
        if(sv!=session.Version||id!=session.User?.Id)return;
        if(cv==cartVersion&&bag.HasValue)BagCount=bag.Value;
        if(wv==wishlistVersion&&wishlist.HasValue)WishlistCount=wishlist.Value;
        Changed?.Invoke();
    }
    private async Task<int?> ReadBag(){try{return(await service.GetCartAsync()).Items.Sum(x=>x.Quantity);}catch{return null;}}
    private async Task<int?> ReadWishlist(){try{return(await service.GetWishlistAsync()).Length;}catch{return null;}}
    public void Dispose()=>service.Updated-=OnUpdated;
}
