using Elvorysa.WebServer.Models;
using Elvorysa.WebServer.Services.Shopping;
namespace Elvorysa.WebServer.State;

// One state per Blazor circuit; never share customer data between users.
public sealed class ShoppingState(IShoppingService service, UiSession session)
{
    private long _version;
    private Guid? _owner;
    private bool _known;
    public int BagCount { get; private set; }
    public int WishlistCount { get; private set; }
    public event Action? Changed;
    public async Task RefreshAsync()
    {
        if(!session.Ready)return;
        var version=++_version;
        var id=session.User?.Id;
        if(!_known||_owner!=id)
        {
            _known=true;_owner=id;BagCount=WishlistCount=0;
            Changed?.Invoke();
        }
        int? bag=null,wishlist=null;
        if(session.Staff)bag=wishlist=0;
        else if(id is null)
        {
            wishlist=0;
            try{bag=await service.GetGuestBagCountAsync();}catch{}
        }
        else
        {
            var b=ReadBag();
            var w=ReadWishlist();
            await Task.WhenAll(b,w);
            bag=await b;wishlist=await w;
        }
        if(version!=_version||id!=session.User?.Id)return;
        if(bag.HasValue)BagCount=bag.Value;
        if(wishlist.HasValue)WishlistCount=wishlist.Value;
        Changed?.Invoke();
    }
    private async Task<int?> ReadBag(){try{return (await service.GetCartAsync()).Items.Sum(x=>x.Quantity);}catch{return null;}}
    private async Task<int?> ReadWishlist(){try{return (await service.GetWishlistAsync()).Length;}catch{return null;}}
}
