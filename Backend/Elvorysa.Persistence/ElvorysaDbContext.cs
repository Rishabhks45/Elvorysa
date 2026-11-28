using Elvorysa.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence;
public sealed class ElvorysaDbContext(DbContextOptions<ElvorysaDbContext> options):DbContext(options)
{
    public DbSet<Category> Categories=>Set<Category>();
    public DbSet<Brand> Brands=>Set<Brand>();
    public DbSet<Product> Products=>Set<Product>();
    public DbSet<ProductCategory> ProductCategories=>Set<ProductCategory>();
    public DbSet<ProductVariant> ProductVariants=>Set<ProductVariant>();
    public DbSet<Inventory> Inventory=>Set<Inventory>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Category>(e=>{e.ToTable("categories");e.HasIndex(x=>x.Slug).IsUnique();e.Property(x=>x.Name).HasMaxLength(160);e.Property(x=>x.Slug).HasMaxLength(180);e.HasOne(x=>x.Parent).WithMany(x=>x.Children).HasForeignKey(x=>x.ParentId).OnDelete(DeleteBehavior.Restrict);e.HasQueryFilter(x=>!x.IsDeleted);});
        b.Entity<Brand>(e=>{e.ToTable("brands");e.HasIndex(x=>x.Slug).IsUnique();e.Property(x=>x.Name).HasMaxLength(160);e.Property(x=>x.Slug).HasMaxLength(180);e.HasQueryFilter(x=>!x.IsDeleted);});
        b.Entity<Product>(e=>{e.ToTable("products");e.HasIndex(x=>x.Slug).IsUnique();e.Property(x=>x.Name).HasMaxLength(200);e.Property(x=>x.Slug).HasMaxLength(220);e.HasOne(x=>x.Brand).WithMany().HasForeignKey(x=>x.BrandId).OnDelete(DeleteBehavior.Restrict);e.HasQueryFilter(x=>!x.IsDeleted);});
        b.Entity<ProductCategory>(e=>{e.ToTable("product_categories");e.HasIndex(x=>new{x.ProductId,x.CategoryId}).IsUnique();e.HasIndex(x=>x.ProductId).IsUnique().HasFilter("is_primary AND NOT is_deleted");e.HasOne(x=>x.Product).WithMany(x=>x.Categories).HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Restrict);e.HasOne(x=>x.Category).WithMany().HasForeignKey(x=>x.CategoryId).OnDelete(DeleteBehavior.Restrict);e.HasQueryFilter(x=>!x.IsDeleted);});
        b.Entity<ProductVariant>(e=>{e.ToTable("product_variants",t=>t.HasCheckConstraint("ck_variant_prices","mrp > 0 AND selling_price >= 0 AND selling_price <= mrp AND cost_price >= 0"));e.Property(x=>x.Sku).HasMaxLength(100);e.Property(x=>x.CombinationKey).HasMaxLength(500);e.HasIndex(x=>x.Sku).IsUnique();e.HasIndex(x=>new{x.ProductId,x.CombinationKey}).IsUnique();e.Property(x=>x.Mrp).HasPrecision(18,2);e.Property(x=>x.SellingPrice).HasPrecision(18,2);e.Property(x=>x.CostPrice).HasPrecision(18,2);e.HasOne(x=>x.Product).WithMany(x=>x.Variants).HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Restrict);e.HasQueryFilter(x=>!x.IsDeleted);});
        b.Entity<Inventory>(e=>{e.ToTable("inventory",t=>t.HasCheckConstraint("ck_inventory_quantity","quantity >= 0 AND reserved_quantity >= 0 AND reserved_quantity <= quantity AND low_stock_threshold >= 0"));e.HasIndex(x=>x.ProductVariantId).IsUnique();e.Property(x=>x.AvailableQuantity).HasComputedColumnSql("quantity - reserved_quantity",stored:true);e.HasOne(x=>x.ProductVariant).WithOne(x=>x.Inventory).HasForeignKey<Inventory>(x=>x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);e.HasQueryFilter(x=>!x.IsDeleted);});
    }
}
