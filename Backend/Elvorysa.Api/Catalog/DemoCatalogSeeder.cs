using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Persistence;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Api.Catalog;

public static class DemoCatalogSeeder
{
    public static async Task RunAsync(IServiceProvider services,IWebHostEnvironment environment,IConfiguration config,CancellationToken ct=default)
    {
        if(!environment.IsDevelopment())throw new InvalidOperationException("Demo catalog seeding is permitted only in Development.");
        await using var scope=services.CreateAsyncScope();
        var db=scope.ServiceProvider.GetRequiredService<ElvorysaDbContext>();
        var catalog=scope.ServiceProvider.GetRequiredService<ICatalogManagement>();
        if((await db.Database.GetPendingMigrationsAsync(ct)).Any())throw new InvalidOperationException("Apply migrations before demo seed.");
        var adminQuery=db.Users.AsNoTracking().Where(x=>x.IsActive&&x.Role==Elvorysa.Domain.Identity.UserRole.Admin);
        var email=config["DemoCatalog:AdminEmail"]?.Trim().ToUpperInvariant();
        if(!string.IsNullOrEmpty(email))adminQuery=adminQuery.Where(x=>x.NormalizedEmail==email);
        var admins=await adminQuery.Select(x=>x.Id).Take(2).ToListAsync(ct);
        if(admins.Count!=1)throw new InvalidOperationException("One active administrator required. Set DemoCatalog:AdminEmail.");
        var actor=admins[0];
        var categories=new Dictionary<string,Guid>();var brands=new Dictionary<string,Guid>();
        static string Image(string name)=>"/uploads/catalog-demo/"+name+".svg";
        foreach(var image in new[]{"serum","lipstick","cream","oil","perfume","wash","sunscreen","blush","clarify","cleanser","baby","sponge"})
            if(!File.Exists(Path.Combine(environment.WebRootPath??Path.Combine(environment.ContentRootPath,"wwwroot"),"uploads","catalog-demo",image+".svg")))throw new InvalidOperationException("Missing image: "+image);
        async Task Category(string name,string slug,string? parent,string? image,int order)
        {
            Guid? parentId=parent is null?null:categories[parent];
            var existing=(await catalog.ListCategoriesAsync(ct)).SingleOrDefault(x=>x.Data.Slug==slug);
            if(existing is not null&&(existing.Data.Name!=name||existing.Data.ParentId!=parentId||!existing.Data.IsActive))throw new InvalidOperationException("Category conflict: "+slug);
            categories[name]=existing?.Id??await catalog.SaveCategoryAsync(null,new CategoryInput(name,slug,parentId,ImageUrl:image,DisplayOrder:order),actor,ct);
        }
        async Task Brand(string name,string slug)
        {
            var existing=(await catalog.ListBrandsAsync(ct)).SingleOrDefault(x=>x.Data.Slug==slug);
            if(existing is not null&&(existing.Data.Name!=name||!existing.Data.IsActive))throw new InvalidOperationException("Brand conflict: "+slug);
            brands[name]=existing?.Id??await catalog.SaveBrandAsync(null,new BrandInput(name,slug),actor,ct);
        }
        async Task<Guid> Attr(string name,string code,CatalogAttributeType type)
        {
            var existing=(await catalog.ListAttributesAsync(ct)).SingleOrDefault(x=>x.Data.Code.Equals(code,StringComparison.OrdinalIgnoreCase));
            if(existing is not null&&(existing.Data.InputType!=type||!existing.Data.IsActive))throw new InvalidOperationException("Attribute conflict: "+code);
            return existing?.Id??await catalog.SaveAttributeAsync(null,new AttributeInput(name,code,type),actor,ct);
        }
        async Task<Guid> Value(Guid attribute,string value,int order,string? color=null)
        {
            var existing=(await catalog.ListAttributeValuesAsync(ct)).SingleOrDefault(x=>x.Data.AttributeId==attribute&&x.Data.Value==value);
            if(existing is not null&&!existing.Data.IsActive)throw new InvalidOperationException("Inactive option: "+value);
            return existing?.Id??await catalog.SaveAttributeValueAsync(null,new AttributeValueInput(attribute,value,color,order),actor,ct);
        }
        async Task Map(string category,Guid attr,bool required,bool axis,int order)
        {
            var input=new CategoryAttributeInput(categories[category],attr,required,true,axis,order);
            var existing=(await catalog.ListCategoryAttributesAsync(ct)).SingleOrDefault(x=>x.Data.CategoryId==input.CategoryId&&x.Data.AttributeId==attr);
            if(existing is not null&&(existing.Data.IsRequired!=required||existing.Data.IsVariantAxis!=axis||!existing.Data.IsFilterable))throw new InvalidOperationException("Category mapping conflict: "+category);
            if(existing is null)await catalog.SaveCategoryAttributeAsync(null,input,actor,ct);
        }
        int inserted=0,skipped=0;
        async Task Product(string name,string slug,string brand,string category,string image,IReadOnlyList<SpecificationInput> specs,IReadOnlyList<VariantInput> variants)
        {
            if(await db.Products.IgnoreQueryFilters().AnyAsync(x=>x.Slug==slug,ct)){skipped++;return;}
            var cat=categories[category];
            await catalog.SaveProductAsync(null,new ProductInput(name,slug,brands[brand],"Demo catalogue product.",cat,[cat],specs,variants,[new ProductImageInput(Image(image),AltText:name,IsPrimary:true)],CatalogProductStatus.Active),actor,true,ct);
            inserted++;
        }
        await Category("Makeup","makeup",null,Image("lipstick"),1);
        await Category("Skin","skin",null,Image("serum"),2);
        await Category("Hair","hair",null,Image("oil"),3);
        await Category("Fragrance","fragrance",null,Image("perfume"),4);
        await Category("Bath & Body","bath-body",null,Image("wash"),5);
        await Category("Men","men",null,Image("cleanser"),6);
        await Category("Tools & Appliances","tools-appliances",null,Image("sponge"),7);
        await Category("Mom & Baby","mom-baby",null,Image("baby"),8);
        await Category("Lips","lips","Makeup",null,1);
        await Category("Serums","serums","Skin",null,1);
        await Category("Sunscreen","sunscreen","Skin",null,2);
        await Category("Hair oil","hair-oil","Hair",null,1);
        await Category("Lipstick","lipstick","Lips",null,1);
        await Brand("GLOW LAB","glow-lab");
        await Brand("ROSE & CO.","rose-co");
        await Brand("SKIN THEORY","skin-theory");
        await Brand("BOTANICA","botanica");
        await Brand("MUSE","muse");
        await Brand("PURE RITUAL","pure-ritual");
        var shade=await Attr("Shade","shade",CatalogAttributeType.Color);
        var rose=await Value(shade,"Rose",1,"#B75B72");var nude=await Value(shade,"Nude",2,"#BF927D");
        var volume=await Attr("Volume","volume",CatalogAttributeType.Dropdown);
        var ml30=await Value(volume,"30 ml",1);var ml50=await Value(volume,"50 ml",2);
        var finish=await Attr("Finish","finish",CatalogAttributeType.Dropdown);
        var matte=await Value(finish,"Matte",1);_=await Value(finish,"Glossy",2);
        var spf=await Attr("SPF","spf",CatalogAttributeType.Number);
        await Map("Lipstick",shade,true,true,1);await Map("Lipstick",finish,false,false,2);
        await Map("Serums",volume,true,true,1);await Map("Sunscreen",spf,true,false,1);
        await Product("Vitamin C Brightening Serum","vitamin-c-brightening-serum","GLOW LAB","Serums","serum",[],[new(null,"GL-001-30",999,699,0,[new(volume,ml30)],OpeningQuantity:20),new(null,"GL-001-50",1299,899,0,[new(volume,ml50)],OpeningQuantity:12)]);
        await Product("Velvet Matte Lip Color","velvet-matte-lip-color","ROSE & CO.","Lipstick","lipstick",[new(finish,AttributeValueId:matte)],[new(null,"GL-002-ROSE",799,499,0,[new(shade,rose)],OpeningQuantity:20),new(null,"GL-002-NUDE",799,529,0,[new(shade,nude)],OpeningQuantity:15)]);
        await Product("Ceramide Barrier Cream","ceramide-barrier-cream","SKIN THEORY","Skin","cream",[],[new(null,"GL-003",1099,849,0,[],OpeningQuantity:20)]);
        await Product("Repair & Shine Hair Oil","repair-shine-hair-oil","BOTANICA","Hair","oil",[],[new(null,"GL-004",899,599,0,[],OpeningQuantity:20)]);
        await Product("Bloom Eau de Parfum","bloom-eau-de-parfum","MUSE","Fragrance","perfume",[],[new(null,"GL-005",1799,1299,0,[],OpeningQuantity:20)]);
        await Product("Hydrating Body Wash","hydrating-body-wash","PURE RITUAL","Bath & Body","wash",[],[new(null,"GL-006",549,399,0,[],OpeningQuantity:20)]);
        await Product("Daily Defence Sunscreen SPF 50","daily-defence-sunscreen-spf-50","GLOW LAB","Sunscreen","sunscreen",[new(spf,NumberValue:50)],[new(null,"GL-007",699,549,0,[],OpeningQuantity:20)]);
        await Product("Soft Focus Liquid Blush","soft-focus-liquid-blush","ROSE & CO.","Makeup","blush",[],[new(null,"GL-008",999,749,0,[],OpeningQuantity:20)]);
        await Product("Clarifying Niacinamide Serum","clarifying-niacinamide-serum","SKIN THEORY","Skin","clarify",[],[new(null,"GL-009",499,299,0,[],OpeningQuantity:20)]);
        await Product("Everyday Grooming Cleanser","everyday-grooming-cleanser","BOTANICA","Men","cleanser",[],[new(null,"GL-010",399,279,0,[],OpeningQuantity:20)]);
        await Product("Gentle Baby Body Lotion","gentle-baby-body-lotion","PURE RITUAL","Mom & Baby","baby",[],[new(null,"GL-011",599,449,0,[],OpeningQuantity:20)]);
        await Product("Satin Beauty Sponge","satin-beauty-sponge","MUSE","Tools & Appliances","sponge",[],[new(null,"GL-012",299,199,0,[],OpeningQuantity:20)]);
        Console.WriteLine($"Demo catalog restored: {inserted} new products; {skipped} existing skipped. No tax, payment or user data seeded.");
    }
}
