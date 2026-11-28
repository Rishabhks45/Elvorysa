using System.Globalization;
using System.Text;
namespace GlowBeauty.Models;

public record CatalogCategory(int Id,string Name,int ParentId,bool Active=true);
public record CatalogBrand(int Id,string Name,bool Active=true);
public record CatalogAttribute(int Id,string Name,string Code,string InputType,bool Active=true);
public record CatalogAttributeValue(int Id,int AttributeId,string Value,int DisplayOrder=0);
public record CatalogMapping(int Id,int CategoryId,int AttributeId,bool Required,bool Variant,bool Filterable,int DisplayOrder);
public sealed class CatalogVariant
{
    public Dictionary<int,int> Options {get;set;} = new();
    public string Sku {get;set;} = "";
    public decimal Mrp {get;set;}
    public decimal Price {get;set;}
    public decimal Cost {get;set;}
    public int Quantity {get;set;}
    public string Image {get;set;} = "";
    public string Key => string.Join(";",Options.OrderBy(x=>x.Key).Select(x=>$"{x.Key}:{x.Value}"));
    public CatalogVariant Copy()=>new(){Options=new(Options),Sku=Sku,Mrp=Mrp,Price=Price,Cost=Cost,Quantity=Quantity,Image=Image};
}
public sealed class CatalogProduct
{
    public int Id {get;set;}
    public string Name {get;set;}="";
    public int CategoryId {get;set;}
    public int BrandId {get;set;}
    public string Description {get;set;}="";
    public string Status {get;set;}="Draft";
    public Dictionary<int,string> Specifications {get;set;} = new();
    public List<CatalogVariant> Variants {get;set;} = [];
    public List<string> Images {get;set;} = [];
    public CatalogProduct Copy()=>new(){Id=Id,Name=Name,CategoryId=CategoryId,BrandId=BrandId,Description=Description,Status=Status,Specifications=new(Specifications),Variants=Variants.Select(v=>v.Copy()).ToList(),Images=new(Images)};
}
public sealed class CatalogManagement
{
    public static readonly string[] InputTypes=["Text","Textarea","Number","Dropdown","MultiSelect","Color","Boolean","Measurement"];
    public static readonly string[] Statuses=["Draft","Active","Inactive"];
    public static bool HasOptions(string type)=>type is "Dropdown" or "MultiSelect" or "Color";
    public static bool CanVariant(string type)=>HasOptions(type)||type=="Measurement";
    public List<CatalogCategory> Categories {get;}=[];
    public List<CatalogBrand> Brands {get;}=[];
    public List<CatalogAttribute> Attributes {get;}=[];
    public List<CatalogAttributeValue> Values {get;}=[];
    public List<CatalogMapping> Mappings {get;}=[];
    public List<CatalogProduct> Products {get;}=[];
    private int _nextProductId=13;
    public CatalogManagement()
    {
        foreach(var c in Catalog.Categories) Categories.Add(new(Next(Categories.Select(x=>x.Id)),c.Name,0));
        foreach(var (root,child) in new[]{("Makeup","Lips"),("Skin","Serums"),("Skin","Sunscreen"),("Hair","Hair oil")})
            Categories.Add(new(Next(Categories.Select(x=>x.Id)),child,Categories.First(x=>x.Name==root).Id));
        Categories.Add(new(Next(Categories.Select(x=>x.Id)),"Lipstick",Categories.First(x=>x.Name=="Lips").Id));
        foreach(var b in Catalog.Products.Select(x=>x.Brand).Distinct())Brands.Add(new(Next(Brands.Select(x=>x.Id)),b));
        Attributes.AddRange([new(1,"Shade","shade","Color"),new(2,"Volume","volume","Measurement"),new(3,"Finish","finish","Dropdown"),new(4,"SPF","spf","Number")]);
        Values.AddRange([new(1,1,"Rose",1),new(2,1,"Nude",2),new(3,2,"30 ml",1),new(4,2,"50 ml",2),new(5,3,"Matte",1),new(6,3,"Glossy",2)]);
        Mappings.AddRange([new(1,Categories.First(x=>x.Name=="Lipstick").Id,1,true,true,true,1),new(2,Categories.First(x=>x.Name=="Lipstick").Id,3,false,false,true,2),new(3,Categories.First(x=>x.Name=="Serums").Id,2,true,true,true,1),new(4,Categories.First(x=>x.Name=="Sunscreen").Id,4,true,false,true,1)]);
        foreach(var p in Catalog.Products)Products.Add(new(){Id=p.Id,Name=p.Name,CategoryId=Categories.First(x=>x.Name==p.Category).Id,BrandId=Brands.First(x=>x.Name==p.Brand).Id,Status="Active",Description="Demo catalogue product.",Images=[$"/images/{p.Image}.svg"],Variants=[new(){Sku=$"GL-{p.Id:D3}",Price=p.Price,Mrp=p.Mrp,Quantity=20}]});
        var lipstick=Products.First(p=>p.Id==2);lipstick.CategoryId=Categories.First(x=>x.Name=="Lipstick").Id;lipstick.Specifications[3]="5";
        lipstick.Variants=[new(){Sku="GL-002-ROSE",Mrp=799,Price=499,Quantity=20,Options=new(){{1,1}}},new(){Sku="GL-002-NUDE",Mrp=799,Price=529,Quantity=15,Options=new(){{1,2}}}];
        var serum=Products.First(p=>p.Id==1);serum.CategoryId=Categories.First(x=>x.Name=="Serums").Id;
        serum.Variants=[new(){Sku="GL-001-30",Mrp=999,Price=699,Quantity=20,Options=new(){{2,3}}},new(){Sku="GL-001-50",Mrp=1299,Price=899,Quantity=12,Options=new(){{2,4}}}];
        var sunscreen=Products.First(p=>p.Id==7);sunscreen.CategoryId=Categories.First(x=>x.Name=="Sunscreen").Id;sunscreen.Specifications[4]="50";
    }
    public static int Next(IEnumerable<int> ids)=>ids.DefaultIfEmpty(0).Max()+1;
    private static bool Eq(string a,string b)=>string.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);
    private static string Need(string value,string label)=>string.IsNullOrWhiteSpace(value)?throw new InvalidOperationException($"{label} is required."):value.Trim();
    private static void Put<T>(List<T> list,T item,int id,Func<T,int> key){var index=list.FindIndex(x=>key(x)==id);if(index<0)list.Add(item);else list[index]=item;}
    public string CategoryPath(int id)
    {
        var names=new List<string>();var seen=new HashSet<int>();
        while(id!=0&&seen.Add(id)){var c=Categories.FirstOrDefault(x=>x.Id==id);if(c is null)break;names.Insert(0,c.Name);id=c.ParentId;}
        return string.Join(" / ",names);
    }
    public bool IsAncestor(int ancestor,int id)
    {
        var seen=new HashSet<int>();
        while(id!=0&&seen.Add(id)){if(id==ancestor)return true;id=Categories.FirstOrDefault(x=>x.Id==id)?.ParentId??0;}
        return false;
    }
    public bool CategoryActive(int id)=>id!=0&&Categories.Any(x=>x.Id==id)&&!Categories.Any(x=>!x.Active&&IsAncestor(x.Id,id));
    public string BrandName(int id)=>Brands.FirstOrDefault(x=>x.Id==id)?.Name??"Unknown";
    public string AttributeName(int id)=>Attributes.FirstOrDefault(x=>x.Id==id)?.Name??"Unknown";
    public string ValueName(int id)=>Values.FirstOrDefault(x=>x.Id==id)?.Value??"Unknown";
    public List<CatalogMapping> EffectiveMappings(int category)
    {
        var result=new Dictionary<int,CatalogMapping>();var seen=new HashSet<int>();
        while(category!=0&&seen.Add(category))
        {
            foreach(var m in Mappings.Where(x=>x.CategoryId==category))if(Attributes.Any(a=>a.Id==m.AttributeId&&a.Active))result.TryAdd(m.AttributeId,m);
            category=Categories.FirstOrDefault(x=>x.Id==category)?.ParentId??0;
        }
        return result.Values.OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.AttributeId).ToList();
    }
    public void SaveCategory(CatalogCategory c)
    {
        var name=Need(c.Name,"Category name");
        if(c.ParentId!=0&&(!Categories.Any(x=>x.Id==c.ParentId)||(c.Id!=0&&IsAncestor(c.Id,c.ParentId))))throw new InvalidOperationException("Choose a valid parent; category cycles are not allowed.");
        if(Categories.Any(x=>x.Id!=c.Id&&x.ParentId==c.ParentId&&Eq(x.Name,name)))throw new InvalidOperationException("A category with this name already exists under that parent.");
        if(c.Id!=0&&Categories.Any(x=>x.Id==c.Id&&x.ParentId!=c.ParentId)&&Products.Any(x=>IsAncestor(c.Id,x.CategoryId)))throw new InvalidOperationException("Move affected products before changing this category's parent.");
        Put(Categories,c with{Id=c.Id==0?Next(Categories.Select(x=>x.Id)):c.Id,Name=name},c.Id,x=>x.Id);
    }
    public void SaveBrand(CatalogBrand b)
    {
        var name=Need(b.Name,"Brand name");
        if(Brands.Any(x=>x.Id!=b.Id&&Eq(x.Name,name)))throw new InvalidOperationException("Brand already exists.");
        Put(Brands,b with{Id=b.Id==0?Next(Brands.Select(x=>x.Id)):b.Id,Name=name},b.Id,x=>x.Id);
    }
    public void SaveAttribute(CatalogAttribute a)
    {
        var name=Need(a.Name,"Attribute name");var code=Need(a.Code,"Attribute code").ToLowerInvariant();
        if(!InputTypes.Contains(a.InputType)||code.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='-'&&c!='_'))throw new InvalidOperationException("Use a supported input type and an alphanumeric code.");
        if(Attributes.Any(x=>x.Id!=a.Id&&(Eq(x.Code,code)||Eq(x.Name,name))))throw new InvalidOperationException("Attribute name or code already exists.");
        if(a.Id!=0&&Attributes.Any(x=>x.Id==a.Id&&(x.InputType!=a.InputType||x.Active!=a.Active))&&(Mappings.Any(x=>x.AttributeId==a.Id)||Values.Any(x=>x.AttributeId==a.Id)))throw new InvalidOperationException("Remove dependent mappings and values before changing type or availability.");
        Put(Attributes,a with{Id=a.Id==0?Next(Attributes.Select(x=>x.Id)):a.Id,Name=name,Code=code},a.Id,x=>x.Id);
    }
    public void SaveValue(CatalogAttributeValue v)
    {
        var val=Need(v.Value,"Option value");
        if(!Attributes.Any(x=>x.Id==v.AttributeId&&(HasOptions(x.InputType)||CanVariant(x.InputType))))throw new InvalidOperationException("Choose an option-based or measurement attribute.");
        if(Values.Any(x=>x.Id!=v.Id&&x.AttributeId==v.AttributeId&&Eq(x.Value,val)))throw new InvalidOperationException("This value already exists.");
        if(Products.Any(p=>p.Variants.Any(x=>x.Options.Values.Contains(v.Id))||p.Specifications.Any(x=>x.Value.Split(';').Contains(v.Id.ToString(CultureInfo.InvariantCulture))))&&Values.Any(x=>x.Id==v.Id&&x.AttributeId!=v.AttributeId))throw new InvalidOperationException("A used value cannot be moved to another attribute.");
        Put(Values,v with{Id=v.Id==0?Next(Values.Select(x=>x.Id)):v.Id,Value=val},v.Id,x=>x.Id);
    }
    public void SaveMapping(CatalogMapping m)
    {
        if(!Categories.Any(x=>x.Id==m.CategoryId)||!Attributes.Any(x=>x.Id==m.AttributeId&&x.Active))throw new InvalidOperationException("Select a category and active attribute.");
        var a=Attributes.First(x=>x.Id==m.AttributeId);
        if(m.Variant&&(!CanVariant(a.InputType)||!Values.Any(x=>x.AttributeId==a.Id)))throw new InvalidOperationException("Variant attributes need predefined values.");
        if(Mappings.Any(x=>x.Id!=m.Id&&x.CategoryId==m.CategoryId&&x.AttributeId==m.AttributeId))throw new InvalidOperationException("This attribute is already mapped to the category.");
        var old=Mappings.FirstOrDefault(x=>x.Id==m.Id);
        if((old is null?(m.Variant||m.Required):(old.CategoryId!=m.CategoryId||old.AttributeId!=m.AttributeId||old.Variant!=m.Variant||(!old.Required&&m.Required)))&&Products.Any(p=>IsAncestor(m.CategoryId,p.CategoryId)||(old is not null&&IsAncestor(old.CategoryId,p.CategoryId))))throw new InvalidOperationException("Move affected products before changing required or variant mappings.");
        Put(Mappings,m with{Id=m.Id==0?Next(Mappings.Select(x=>x.Id)):m.Id},m.Id,x=>x.Id);
    }
    public void Delete(string kind,int id)
    {
        switch(kind)
        {
            case "categories":
                if(Categories.Any(x=>x.ParentId==id)||Products.Any(x=>x.CategoryId==id)||Mappings.Any(x=>x.CategoryId==id))throw new InvalidOperationException("Category has children, products or mappings.");
                Categories.RemoveAll(x=>x.Id==id);break;
            case "brands":
                if(Products.Any(x=>x.BrandId==id))throw new InvalidOperationException("Brand is used by products.");
                Brands.RemoveAll(x=>x.Id==id);break;
            case "attributes":
                if(Values.Any(x=>x.AttributeId==id)||Mappings.Any(x=>x.AttributeId==id)||Products.Any(x=>x.Specifications.ContainsKey(id)||x.Variants.Any(v=>v.Options.ContainsKey(id))))throw new InvalidOperationException("Attribute has dependent records.");
                Attributes.RemoveAll(x=>x.Id==id);break;
            case "attribute-values":
                var value=Values.FirstOrDefault(x=>x.Id==id);
                if(value is not null&&Products.Any(p=>p.Variants.Any(v=>v.Options.Values.Contains(id))||(p.Specifications.TryGetValue(value.AttributeId,out var s)&&s.Split(';').Contains(id.ToString(CultureInfo.InvariantCulture)))))throw new InvalidOperationException("Value is used by a product.");
                if(value is not null&&Mappings.Any(x=>x.AttributeId==value.AttributeId&&x.Variant)&&!Values.Any(x=>x.AttributeId==value.AttributeId&&x.Id!=id))throw new InvalidOperationException("A mapped variant axis must retain at least one option.");
                Values.RemoveAll(x=>x.Id==id);break;
            case "category-attributes":
                var m=Mappings.FirstOrDefault(x=>x.Id==id);
                if(m is not null&&Products.Any(p=>IsAncestor(m.CategoryId,p.CategoryId)))throw new InvalidOperationException("Mapping is used by products.");
                Mappings.RemoveAll(x=>x.Id==id);break;
            case "products": Products.RemoveAll(x=>x.Id==id);break;
            default:throw new InvalidOperationException("Unknown catalogue module.");
        }
    }
    public List<CatalogVariant> Generate(CatalogProduct p,Dictionary<int,HashSet<int>> selections)
    {
        var axes=EffectiveMappings(p.CategoryId).Where(x=>x.Variant).ToArray();
        var combos=new List<Dictionary<int,int>>{new()};
        foreach(var axis in axes)
        {
            var options=Values.Where(v=>v.AttributeId==axis.AttributeId&&selections.TryGetValue(axis.AttributeId,out var chosen)&&chosen.Contains(v.Id)).OrderBy(v=>v.DisplayOrder).ToArray();
            if(options.Length==0)throw new InvalidOperationException($"Select at least one {AttributeName(axis.AttributeId)} value.");
            if((long)combos.Count*options.Length>200)throw new InvalidOperationException("Maximum 200 combinations per demo product.");
            combos=combos.SelectMany(c=>options.Select(o=>{var n=new Dictionary<int,int>(c);n[axis.AttributeId]=o.Id;return n;})).ToList();
        }
        var prefix=p.Id==0?$"GL-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}":$"GL-{p.Id:D3}";
        return combos.Select((c,i)=>{var v=new CatalogVariant{Options=c,Sku=c.Count==0?prefix:prefix+"-"+string.Join("-",c.OrderBy(x=>x.Key).Select(x=>x.Value))};return p.Variants.FirstOrDefault(old=>old.Key==v.Key)?.Copy()??v;}).ToList();
    }
    public void ValidateProduct(CatalogProduct p)
    {
        Need(p.Name,"Product name");
        if(!CategoryActive(p.CategoryId)||!Brands.Any(x=>x.Id==p.BrandId&&x.Active))throw new InvalidOperationException("Select an active category and brand.");
        if(!Statuses.Contains(p.Status)||p.Variants.Count is <1 or >200)throw new InvalidOperationException("Choose a status and generate 1–200 variants.");
        var maps=EffectiveMappings(p.CategoryId);
        var axes=maps.Where(x=>x.Variant).Select(x=>x.AttributeId).ToHashSet();
        foreach(var m in maps.Where(x=>!x.Variant))
        {
            var a=Attributes.First(x=>x.Id==m.AttributeId);p.Specifications.TryGetValue(a.Id,out var value);
            if(string.IsNullOrWhiteSpace(value)){if(m.Required)throw new InvalidOperationException($"{a.Name} is required.");continue;}
            if(a.InputType=="Number"&&!decimal.TryParse(value,NumberStyles.Number,CultureInfo.InvariantCulture,out _))throw new InvalidOperationException($"{a.Name} must be numeric.");
            if(a.InputType=="Boolean"&&value is not ("Yes" or "No"))throw new InvalidOperationException($"{a.Name} must be Yes or No.");
            if(HasOptions(a.InputType))
            {
                var ids=value.Split(';');
                if((a.InputType!="MultiSelect"&&ids.Length!=1)||ids.Any(s=>!int.TryParse(s,out var id)||!Values.Any(v=>v.Id==id&&v.AttributeId==a.Id)))throw new InvalidOperationException($"Choose valid {a.Name} options.");
            }
        }
        if(p.Variants.Select(x=>x.Key).Distinct().Count()!=p.Variants.Count)throw new InvalidOperationException("Duplicate variant combinations.");
        var skus=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var v in p.Variants)
        {
            if(!axes.SetEquals(v.Options.Keys)||v.Options.Any(o=>!Values.Any(x=>x.Id==o.Value&&x.AttributeId==o.Key)))throw new InvalidOperationException("Generate variants for the selected category.");
            var sku=Need(v.Sku,"SKU");
            if(!skus.Add(sku)||Products.Where(x=>x.Id!=p.Id).SelectMany(x=>x.Variants).Any(x=>Eq(x.Sku,sku)))throw new InvalidOperationException($"Duplicate SKU: {sku}");
            if(v.Price<0||v.Mrp<=0||v.Price>v.Mrp||v.Cost<0||v.Quantity<0)throw new InvalidOperationException("MRP must be positive; price cannot exceed MRP; cost and quantity must be non-negative.");
            if(v.Image!=""&&!p.Images.Contains(v.Image))throw new InvalidOperationException("Variant image must be in the product gallery.");
        }
    }
    public void SaveProduct(CatalogProduct p)
    {
        ValidateProduct(p);var copy=p.Copy();copy.Name=copy.Name.Trim();foreach(var v in copy.Variants)v.Sku=v.Sku.Trim();
        var allowed=EffectiveMappings(copy.CategoryId).Where(x=>!x.Variant).Select(x=>x.AttributeId).ToHashSet();
        copy.Specifications=copy.Specifications.Where(x=>allowed.Contains(x.Key)).ToDictionary(x=>x.Key,x=>x.Value);
        if(copy.Id==0)copy.Id=_nextProductId++;
        Put(Products,copy,copy.Id,x=>x.Id);p.Id=copy.Id;
    }
    public int BulkPrice(IEnumerable<int> ids,decimal percent)
    {
        var targets=Products.Where(p=>ids.Contains(p.Id)).SelectMany(p=>p.Variants).ToList();
        if(targets.Count==0)throw new InvalidOperationException("Select products first.");
        if(percent < -100 || percent > 1000)throw new InvalidOperationException("Enter a percentage from -100 to 1000.");
        List<(CatalogVariant Variant,decimal Price)> changes;
        try{changes=targets.Select(v=>(Variant:v,Price:decimal.Round(v.Price*(1+percent/100),2,MidpointRounding.AwayFromZero))).ToList();}
        catch(OverflowException){throw new InvalidOperationException("Price calculation exceeds the supported range. No prices changed.");}
        if(changes.Any(x=>x.Price>x.Variant.Mrp))throw new InvalidOperationException("At least one new price exceeds MRP. No prices changed.");
        foreach(var x in changes)x.Variant.Price=x.Price;
        return changes.Count;
    }
    public int ImportCsv(string text)
    {
        var rows=ParseCsv(text);
        var header=new[]{"Name","CategoryPath","Brand","SKU","MRP","Price","Quantity"};
        var extended=header.Concat(new[]{"Specifications","VariantOptions"}).ToArray();
        var actual=rows.Count>0?rows[0].Select(x=>x.Trim().TrimStart('\uFEFF')).ToArray():Array.Empty<string>();
        if(!actual.SequenceEqual(header,StringComparer.OrdinalIgnoreCase)&&!actual.SequenceEqual(extended,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("Use the supplied seven- or nine-column import template.");
        if(rows.Count<2||rows.Count>501)throw new InvalidOperationException("Import requires 1–500 data rows.");
        var pending=new Dictionary<string,CatalogProduct>(StringComparer.OrdinalIgnoreCase);
        var skus=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for(var i=1;i<rows.Count;i++)
        {
            var r=rows[i];if(r.All(string.IsNullOrWhiteSpace))continue;
            try
            {
                if(r.Length!=actual.Length)throw new InvalidOperationException($"Expected {actual.Length} columns.");
                var c=Categories.FirstOrDefault(x=>Eq(CategoryPath(x.Id),r[1]))??throw new InvalidOperationException("Unknown category path.");
                var b=Brands.FirstOrDefault(x=>Eq(x.Name,r[2]))??throw new InvalidOperationException("Unknown brand.");
                var name=Need(r[0],"Product name");var sku=Need(r[3],"SKU");
                if(!decimal.TryParse(r[4],NumberStyles.Number,CultureInfo.InvariantCulture,out var mrp)||!decimal.TryParse(r[5],NumberStyles.Number,CultureInfo.InvariantCulture,out var price)||!int.TryParse(r[6],NumberStyles.Integer,CultureInfo.InvariantCulture,out var qty))throw new InvalidOperationException("Invalid numeric values.");
                if(!skus.Add(sku))throw new InvalidOperationException("Duplicate SKU in file.");
                var maps=EffectiveMappings(c.Id);
                var specs=new Dictionary<int,string>();
                foreach(var pair in ReadAssignments(r.Length==9?r[7]:""))
                {
                    var a=Attributes.FirstOrDefault(x=>Eq(x.Code,pair.Key)&&maps.Any(m=>m.AttributeId==x.Id&&!m.Variant))??throw new InvalidOperationException($"Unknown specification: {pair.Key}");
                    specs.Add(a.Id,HasOptions(a.InputType)?string.Join(";",pair.Value.Split('|').Select(v=>ResolveValue(a.Id,v))):pair.Value);
                }
                var options=new Dictionary<int,int>();
                foreach(var pair in ReadAssignments(r.Length==9?r[8]:""))
                {
                    var a=Attributes.FirstOrDefault(x=>Eq(x.Code,pair.Key)&&maps.Any(m=>m.AttributeId==x.Id&&m.Variant))??throw new InvalidOperationException($"Unknown variant axis: {pair.Key}");
                    options.Add(a.Id,ResolveValue(a.Id,pair.Value));
                }
                var key=$"{c.Id}:{b.Id}:{name}";
                if(!pending.TryGetValue(key,out var p))pending.Add(key,p=new CatalogProduct{Name=name,CategoryId=c.Id,BrandId=b.Id,Status="Draft",Specifications=specs});
                else if(!p.Specifications.OrderBy(x=>x.Key).SequenceEqual(specs.OrderBy(x=>x.Key)))throw new InvalidOperationException("Specifications must match across all rows of the same product.");
                p.Variants.Add(new(){Sku=sku,Mrp=mrp,Price=price,Quantity=qty,Options=options});
            }
            catch(Exception ex) when(ex is InvalidOperationException or ArgumentException){throw new InvalidOperationException($"Import row {i+1}: {ex.Message} No products imported.");}
        }
        if(pending.Count==0)throw new InvalidOperationException("No product rows found.");
        foreach(var p in pending.Values)
        {
            try{ValidateProduct(p);}catch(InvalidOperationException ex){throw new InvalidOperationException($"{p.Name}: {ex.Message} No products imported.");}
        }
        foreach(var p in pending.Values)SaveProduct(p);
        return pending.Count;
    }
    private int ResolveValue(int attributeId,string value)=>Values.FirstOrDefault(v=>v.AttributeId==attributeId&&Eq(v.Value,value))?.Id??throw new InvalidOperationException($"Unknown option '{value}' for {AttributeName(attributeId)}.");
    private static IEnumerable<KeyValuePair<string,string>> ReadAssignments(string input)
    {
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var field in input.Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {
            var index=field.IndexOf('=');
            if(index<=0||index==field.Length-1)throw new InvalidOperationException("Use attribute-code=value.");
            var code=field[..index].Trim();var value=field[(index+1)..].Trim();
            if(!seen.Add(code))throw new InvalidOperationException($"Duplicate attribute {code}.");
            yield return new(code,value);
        }
    }
    private static List<string[]> ParseCsv(string text)
    {
        var result=new List<string[]>();var row=new List<string>();var value=new StringBuilder();bool quoted=false;
        for(int i=0;i<text.Length;i++)
        {
            var c=text[i];if(c=='"'){if(quoted&&i+1<text.Length&&text[i+1]=='"'){value.Append('"');i++;}else quoted=!quoted;}
            else if(c==','&&!quoted){row.Add(value.ToString());value.Clear();}
            else if((c=='\n'||c=='\r')&&!quoted){if(c=='\r'&&i+1<text.Length&&text[i+1]=='\n')i++;row.Add(value.ToString());result.Add(row.ToArray());row.Clear();value.Clear();}
            else value.Append(c);
        }
        if(quoted)throw new InvalidOperationException("Unclosed CSV quote.");
        if(row.Count>0||value.Length>0){row.Add(value.ToString());result.Add(row.ToArray());}return result;
    }
}
