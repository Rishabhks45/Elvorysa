namespace GlowBeauty.Models;
public record Product(int Id, string Brand, string Name, string Category, decimal Price, decimal Mrp, string Rating, int Reviews, string Image, string Concern, string Badge)
{
    public int Discount => Mrp > 0 ? (int)((Mrp - Price) * 100 / Mrp) : 0;
    public string ImageUrl => Image.StartsWith("data:",StringComparison.Ordinal)||Image.StartsWith('/') ? Image : $"/images/{Image}.svg";
}
public record Category(string Name, string Image, string Color);
public record Hero(string Eyebrow, string Title, string Subtitle, string Image, string Color, string Footer, string Category);
public static class Catalog
{
    public static readonly Product[] Products = [
        new(1,"GLOW LAB","Vitamin C Brightening Serum","Skin",699,999,"4.8",234,"serum","Dullness","Bestseller"),
        new(2,"ROSE & CO.","Velvet Matte Lip Color","Makeup",499,799,"4.6",184,"lipstick","","Bestseller"),
        new(3,"SKIN THEORY","Ceramide Barrier Cream","Skin",849,1099,"4.9",321,"cream","Dryness","Bestseller"),
        new(4,"BOTANICA","Repair & Shine Hair Oil","Hair",599,899,"4.7",126,"oil","","Bestseller"),
        new(5,"MUSE","Bloom Eau de Parfum","Fragrance",1299,1799,"4.8",92,"perfume","","New"),
        new(6,"PURE RITUAL","Hydrating Body Wash","Bath & Body",399,549,"4.5",73,"wash","Dryness","New"),
        new(7,"GLOW LAB","Daily Defence Sunscreen SPF 50","Skin",549,699,"4.7",142,"sunscreen","Sun protection","New"),
        new(8,"ROSE & CO.","Soft Focus Liquid Blush","Makeup",749,999,"4.8",108,"blush","","New"),
        new(9,"SKIN THEORY","Clarifying Niacinamide Serum","Skin",299,499,"4.5",88,"clarify","Acne",""),
        new(10,"BOTANICA","Everyday Grooming Cleanser","Men",279,399,"4.4",43,"cleanser","",""),
        new(11,"PURE RITUAL","Gentle Baby Body Lotion","Mom & Baby",449,599,"4.6",52,"baby","Dryness",""),
        new(12,"MUSE","Satin Beauty Sponge","Tools & Appliances",199,299,"4.5",64,"sponge","","") ];
    public static readonly Category[] Categories = [new("Makeup","lipstick","#f3dce0"),new("Skin","serum","#e8e5db"),new("Hair","oil","#e2e8de"),new("Fragrance","perfume","#efe0d6"),new("Bath & Body","wash","#e1e7e7"),new("Men","cleanser","#e5e4df"),new("Tools & Appliances","sponge","#e9dce8"),new("Mom & Baby","baby","#f2e7d9")];
    public static readonly Hero[] Heroes = [new("ALL-TIME FAVOURITES","UP TO\n60% OFF","on must-have beauty staples","hero-reference.jpg","#d8dcda","MAKEUP   •   SKINCARE   •   HAIRCARE   •   FRAGRANCE","All"),new("THE SKIN EDIT","MEET YOUR\nDAILY GLOW","everyday rituals for radiant skin","hero-skin.svg","#efe4d8","GLOW LAB   •   SKIN THEORY   •   BOTANICA","Skin"),new("COLOUR YOUR DAY","BEAUTY\nIN BLOOM","discover your next makeup obsession","hero-makeup.svg","#f2dce1","ROSE & CO.   •   MUSE   •   GLOW LAB","Makeup")];
}
