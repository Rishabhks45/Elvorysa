namespace GlowBeauty.Models;
public sealed record BagKey(int ProductId,string Sku);
public sealed record BagLine(BagKey Key,string Name,string Brand,string Variant,string Image,decimal Price,int Quantity,int Available,bool Valid);
public sealed record CustomerReview(int ProductId,string Author,int Rating,string Comment,DateTime CreatedAt);
public sealed record RewardEntry(DateTime Date,string Description,decimal WalletChange,int PointsChange);
public sealed class CustomerRewards
{
    public decimal Wallet {get;set;}=100;
    public int Points {get;set;}=100;
    public HashSet<string> RedeemedCards {get;}=new(StringComparer.OrdinalIgnoreCase);
    public List<RewardEntry> History {get;}=[new(DateTime.Now,"Demo welcome credit",100,100)];
}
public sealed class ShopState(CatalogManagement catalog)
{
    public CatalogManagement CatalogState=>catalog;
    public HashSet<int> Wishes {get;}=[];
    public HashSet<int> Compare {get;}=[];
    public List<int> RecentlyViewed {get;}=[];
    public Dictionary<BagKey,int> Cart {get;}=new();
    public List<DemoOrder> Orders {get;}=[new("GL1001",new DateTime(2026,11,20),699,"Delivered",[new(1,1,"GL-001-30","Vitamin C Brightening Serum","Volume: 30 ml",699,"/images/serum.svg")])];
    public List<string> Addresses {get;}=["Home · 24 Park Avenue, New Delhi, 110001"];
    public List<CustomerReview> Reviews {get;}=[];
    public string Name {get;set;}="Alex Sharma";
    public string Email {get;set;}="alex@example.com";
    public string Phone {get;set;}="";
    public bool SignedIn {get;set;}
    public UserRole? Role {get;set;}
    public bool IsCustomer=>SignedIn&&Role==UserRole.Customer;
    public bool CouponApplied {get;set;}
    public bool UseWallet {get;set;}
    public bool UsePoints {get;set;}
    private readonly Dictionary<string,CustomerRewards> _rewards=new(StringComparer.OrdinalIgnoreCase);
    public CustomerRewards Rewards {get{if(!_rewards.TryGetValue(Email,out var r))_rewards[Email]=r=new();return r;}}
    public IEnumerable<CatalogProduct> ActiveProducts=>catalog.Products.Where(p=>p.Status=="Active"&&catalog.CategoryActive(p.CategoryId)&&catalog.Brands.Any(b=>b.Id==p.BrandId&&b.Active)&&p.Variants.Count>0);
    public CatalogProduct? Find(int id)=>ActiveProducts.FirstOrDefault(x=>x.Id==id);
    public string RootCategory(int id)=>catalog.CategoryPath(id).Split(" / ")[0];
    public bool InCategory(int productId,string name)=>string.IsNullOrEmpty(name)||catalog.Categories.Any(c=>(catalog.CategoryPath(c.Id)==name||c.Name==name)&&Find(productId) is {} p&&catalog.IsAncestor(c.Id,p.CategoryId));
    public Product[] Products=>ActiveProducts.Select(Project).ToArray();
    public Category[] Categories=>catalog.Categories.Where(c=>c.ParentId==0&&catalog.CategoryActive(c.Id)).Select(c=>Catalog.Categories.FirstOrDefault(x=>x.Name==c.Name)??new Category(c.Name,"serum","#f3ebe7")).ToArray();
    public Product Project(CatalogProduct p)
    {
        var seed=Catalog.Products.FirstOrDefault(x=>x.Id==p.Id);
        var variant=p.Variants.OrderBy(x=>x.Price).First();
        var reviews=Reviews.Where(x=>x.ProductId==p.Id).ToList();
        var count=(seed?.Reviews??0)+reviews.Count;
        var rating=count==0?"New":(((decimal.TryParse(seed?.Rating,System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.InvariantCulture,out var sr)?sr:0)*(seed?.Reviews??0)+reviews.Sum(x=>x.Rating))/count).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
        return new(p.Id,catalog.BrandName(p.BrandId),p.Name,RootCategory(p.CategoryId),variant.Price,variant.Mrp,rating,count,p.Images.FirstOrDefault()??"/images/serum.svg",seed?.Concern??"",seed?.Badge??"New");
    }
    public string VariantLabel(CatalogVariant v)=>v.Options.Count==0?"Default":string.Join(" / ",v.Options.OrderBy(x=>x.Key).Select(x=>$"{catalog.AttributeName(x.Key)}: {catalog.ValueName(x.Value)}"));
    public string SpecText(CatalogProduct p,int id)
    {
        if(!p.Specifications.TryGetValue(id,out var value))return "";
        var attr=catalog.Attributes.FirstOrDefault(x=>x.Id==id);
        return attr is not null&&CatalogManagement.HasOptions(attr.InputType)?string.Join(", ",value.Split(';').Select(s=>int.TryParse(s,out var n)?catalog.ValueName(n):s)):value;
    }
    public IEnumerable<string> FilterValues(CatalogProduct p,int id)
    {
        var m=catalog.EffectiveMappings(p.CategoryId).FirstOrDefault(x=>x.AttributeId==id&&x.Filterable);
        if(m is null)return [];
        if(m.Variant)return p.Variants.Where(v=>v.Options.ContainsKey(id)).Select(v=>catalog.ValueName(v.Options[id])).Distinct();
        if(!p.Specifications.TryGetValue(id,out var value)||string.IsNullOrWhiteSpace(value))return [];
        var a=catalog.Attributes.First(x=>x.Id==id);
        return CatalogManagement.HasOptions(a.InputType)?value.Split(';').Select(s=>int.TryParse(s,out var n)?catalog.ValueName(n):s):new[]{value};
    }
    public bool MatchesSearch(int id,string query)
    {
        var p=Find(id);if(p is null)return false;
        var projected=Project(p);
        var text=string.Join(" ",new[]{p.Name,projected.Brand,catalog.CategoryPath(p.CategoryId),p.Description,projected.Concern}.Concat(p.Variants.Select(v=>v.Sku+" "+VariantLabel(v))).Concat(p.Specifications.Keys.Select(k=>SpecText(p,k))));
        return query.Split(' ',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).All(term=>text.Contains(term,StringComparison.OrdinalIgnoreCase));
    }
    public bool MatchesFilters(int id,IReadOnlyDictionary<int,string> filters,decimal maxPrice)
    {
        var p=Find(id);if(p is null)return false;
        var maps=catalog.EffectiveMappings(p.CategoryId);
        foreach(var f in filters)
        {
            var map=maps.FirstOrDefault(m=>m.AttributeId==f.Key&&m.Filterable);
            if(map is null||(!map.Variant&&!FilterValues(p,f.Key).Contains(f.Value)))return false;
        }
        return p.Variants.Any(v=>v.Price<=maxPrice&&filters.Where(f=>maps.Any(m=>m.AttributeId==f.Key&&m.Variant)).All(f=>v.Options.TryGetValue(f.Key,out var option)&&catalog.ValueName(option)==f.Value));
    }
    public void ViewProduct(int id){RecentlyViewed.Remove(id);RecentlyViewed.Insert(0,id);if(RecentlyViewed.Count>12)RecentlyViewed.RemoveAt(12);}
    public IEnumerable<Product> RecentProducts=>RecentlyViewed.Select(id=>Find(id)).OfType<CatalogProduct>().Select(Project);
    public bool ToggleCompare(int id){if(Compare.Remove(id))return true;if(Compare.Count>=4||Find(id) is null)return false;Compare.Add(id);return true;}
    public void Wish(Product p){if(!Wishes.Add(p.Id))Wishes.Remove(p.Id);}
    public IEnumerable<BagLine> Lines=>Cart.Select(entry=>{
        var p=Find(entry.Key.ProductId);var v=p?.Variants.FirstOrDefault(x=>x.Sku==entry.Key.Sku);
        return new BagLine(entry.Key,p?.Name??"Unavailable product",p is null?"":catalog.BrandName(p.BrandId),v is null?entry.Key.Sku:VariantLabel(v),v is not null&&!string.IsNullOrEmpty(v.Image)?v.Image:p?.Images.FirstOrDefault()??"/images/serum.svg",v?.Price??0,entry.Value,v?.Quantity??0,v is not null&&entry.Value<=v.Quantity);
    });
    public int Count=>Cart.Values.Sum();
    public decimal Total=>Lines.Sum(x=>x.Price*x.Quantity);
    public string? Add(int productId,string sku,int quantity=1)=>Change(new(productId,sku),quantity);
    public string? Change(BagKey key,int delta)
    {
        var next=Cart.GetValueOrDefault(key)+delta;
        if(next<=0){Cart.Remove(key);return null;}
        var v=Find(key.ProductId)?.Variants.FirstOrDefault(x=>x.Sku==key.Sku);
        if(delta>0&&(v is null||next>v.Quantity))return "Requested quantity is not available.";
        Cart[key]=next;return null;
    }
    public decimal Shipping=>Total>=999||Total==0?0:49;
    public decimal Discount=>CouponApplied?decimal.Round(Total/10,2):0;
    public decimal BeforeRewards=>Math.Max(0,Total+Shipping-Discount);
    public decimal PointsCredit=>IsCustomer&&UsePoints?Math.Min(Math.Floor(BeforeRewards),Rewards.Points):0;
    public decimal WalletCredit=>IsCustomer&&UseWallet?Math.Min(BeforeRewards-PointsCredit,Rewards.Wallet):0;
    public decimal GrandTotal=>BeforeRewards-PointsCredit-WalletCredit;
    public string RedeemGift(string code)
    {
        if(!IsCustomer)return "Sign in as a customer first.";
        if(!string.Equals(code.Trim(),"GLOWGIFT500",StringComparison.OrdinalIgnoreCase))return "Invalid demo gift card.";
        if(!Rewards.RedeemedCards.Add("GLOWGIFT500"))return "Gift card already redeemed.";
        Rewards.Wallet+=500;Rewards.History.Insert(0,new(DateTime.Now,"Demo gift card redeemed",500,0));return "₹500 added to demo wallet.";
    }
    public string? SubmitReview(int productId,int rating,string comment)
    {
        if(!IsCustomer)return "Sign in as a customer to review.";
        if(Find(productId) is null||rating is <1 or >5||string.IsNullOrWhiteSpace(comment)||comment.Trim().Length>1000)return "Enter a rating and a review of up to 1000 characters.";
        if(Reviews.Any(r=>r.ProductId==productId&&r.Author==Email))return "You already reviewed this product in this session.";
        Reviews.Insert(0,new(productId,Email,rating,comment.Trim(),DateTime.Now));return null;
    }
    public DemoOrder Place(string recipient,string phone,string address,string payment)
    {
        var lines=Lines.ToList();if(lines.Count==0||lines.Any(x=>!x.Valid))throw new InvalidOperationException("Review unavailable items or stock quantities before checkout.");
        var total=GrandTotal;var wallet=WalletCredit;var points=(int)PointsCredit;var earned=IsCustomer?(int)Math.Floor(total/100):0;
        foreach(var l in lines)Find(l.Key.ProductId)!.Variants.First(v=>v.Sku==l.Key.Sku).Quantity-=l.Quantity;
        if(IsCustomer){Rewards.Wallet-=wallet;Rewards.Points-=points;Rewards.Points+=earned;Rewards.History.Insert(0,new(DateTime.Now,"Demo order rewards",-wallet,earned-points));}
        var order=new DemoOrder($"GL{1001+Orders.Count}",DateTime.Now,total,"Confirmed",lines.Select(x=>new OrderLine(x.Key.ProductId,x.Quantity,x.Key.Sku,x.Name,x.Variant,x.Price,x.Image)).ToArray(),recipient,phone,address,payment);
        Orders.Insert(0,order);Cart.Clear();CouponApplied=UseWallet=UsePoints=false;return order;
    }
}
public record OrderLine(int ProductId,int Quantity,string Sku,string Name,string Variant,decimal UnitPrice,string Image);
public record DemoOrder(string Id,DateTime Date,decimal Total,string Status,OrderLine[] Lines,string Recipient="",string Phone="",string Address="",string Payment="");
