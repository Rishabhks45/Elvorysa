namespace Elvorysa.Domain.Catalog;
public abstract class Entity
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public DateTimeOffset CreatedAt {get;set;}=DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt {get;set;}
    public bool IsDeleted {get;set;}
}
public sealed class Category:Entity
{
    public Guid? ParentId {get;set;}
    public Category? Parent {get;set;}
    public ICollection<Category> Children {get;set;}=[];
    public string Name {get;set;}="";
    public string Slug {get;set;}="";
    public bool IsActive {get;set;}=true;
}
public sealed class Brand:Entity
{
    public string Name {get;set;}="";
    public string Slug {get;set;}="";
    public bool IsActive {get;set;}=true;
}
public enum ProductStatus { Draft=1,Active=2,Inactive=3 }
public sealed class Product:Entity
{
    public Guid BrandId {get;set;}
    public Brand Brand {get;set;}=null!;
    public string Name {get;set;}="";
    public string Slug {get;set;}="";
    public string Description {get;set;}="";
    public ProductStatus Status {get;set;}=ProductStatus.Draft;
    public ICollection<ProductVariant> Variants {get;set;}=[];
    public ICollection<ProductCategory> Categories {get;set;}=[];
}
public sealed class ProductCategory:Entity
{
    public Guid ProductId {get;set;}
    public Product Product {get;set;}=null!;
    public Guid CategoryId {get;set;}
    public Category Category {get;set;}=null!;
    public bool IsPrimary {get;set;}
}
public sealed class ProductVariant:Entity
{
    public Guid ProductId {get;set;}
    public Product Product {get;set;}=null!;
    public string Sku {get;set;}="";
    public string CombinationKey {get;set;}="";
    public decimal Mrp {get;set;}
    public decimal SellingPrice {get;set;}
    public decimal CostPrice {get;set;}
    public bool IsActive {get;set;}=true;
    public Inventory? Inventory {get;set;}
}
public sealed class Inventory:Entity
{
    public Guid ProductVariantId {get;set;}
    public ProductVariant ProductVariant {get;set;}=null!;
    public int Quantity {get;set;}
    public int ReservedQuantity {get;set;}
    public int AvailableQuantity {get;private set;}
    public int LowStockThreshold {get;set;}=5;
    public static int CalculateAvailable(int quantity,int reserved)
    {
        if(quantity<0||reserved<0||reserved>quantity)throw new ArgumentOutOfRangeException(nameof(reserved));
        return quantity-reserved;
    }
}
