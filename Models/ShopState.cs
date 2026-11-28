namespace GlowBeauty.Models;
public sealed class ShopState
{
    public HashSet<int> Wishes { get; } = [];
    public Dictionary<int,int> Cart { get; } = [];
    public List<DemoOrder> Orders { get; } = [new("GL1001", new DateTime(2026,11,20), 699, "Delivered", [new(1,1)])];
    public List<string> Addresses { get; } = ["Home · 24 Park Avenue, New Delhi, 110001"];
    public string Name { get; set; } = "Alex Sharma";
    public string Email { get; set; } = "alex@example.com";
    public string Phone { get; set; } = "";
    public bool SignedIn { get; set; }
    public UserRole? Role { get; set; }
    public int Count => Cart.Values.Sum();
    public int Total => Cart.Sum(x => Catalog.Products.First(p => p.Id == x.Key).Price*x.Value);
    public void Add(Product p) => Change(p.Id,1);
    public void Change(int id,int delta) { var n=Cart.GetValueOrDefault(id)+delta; if(n<=0) Cart.Remove(id); else Cart[id]=n; }
    public void Wish(Product p) { if(!Wishes.Add(p.Id)) Wishes.Remove(p.Id); }
    public DemoOrder Place(int total) { var order=new DemoOrder($"GL{1001+Orders.Count}",DateTime.Now,total,"Confirmed",Cart.Select(x=>new OrderLine(x.Key,x.Value)).ToArray()); Orders.Insert(0,order); Cart.Clear(); return order; }
}
public record OrderLine(int ProductId,int Quantity);
public record DemoOrder(string Id,DateTime Date,int Total,string Status,OrderLine[] Lines);
