using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Elvorysa.Contracts;

namespace Elvorysa.WebServer.Models;
public static class CatalogImportBuilder
{
    public const string Header = "Name,CategoryPath,Brand,SKU,MRP,Price,Quantity,Specifications,VariantOptions";
    public static string CategoryPath(CategoryAdminDto category, IReadOnlyList<CategoryAdminDto> categories)
    {
        var names = new List<string>
        {
            category.Data.Name
        };
        var seen = new HashSet<Guid>
        {
            category.Id
        };
        var parent = category.Data.ParentId;
        while (parent.HasValue && seen.Add(parent.Value) && categories.FirstOrDefault(x => x.Id == parent.Value)is { } c)
        {
            names.Insert(0, c.Data.Name);
            parent = c.Data.ParentId;
        }

        return string.Join(" / ", names);
    }

    private static bool Eq(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
    private static string Need(string s, string field) => !string.IsNullOrWhiteSpace(s) ? s.Trim() : throw new InvalidOperationException(field + " is required.");
    private sealed record Draft(string Name, string Slug, Guid Category, Guid Brand, SpecificationInput[] Specs, List<VariantInput> Variants);
    public static async Task<ProductImportRequest> BuildAsync(string csv, IReadOnlyList<CategoryAdminDto> categories, IReadOnlyList<BrandAdminDto> brands, Func<Guid, Task<EffectiveAttributeDto[]>> loadAttributes)
    {
        if (csv.Length > 3 * 1024 * 1024)
            throw new InvalidOperationException("CSV exceeds 3 MB.");
        var rows = Parse(csv).Where(x => x.Any(v => !string.IsNullOrWhiteSpace(v))).ToArray();
        if (rows.Length is < 2 or > 501)
            throw new InvalidOperationException("Import requires 1–500 data rows.");
        var header = rows[0].Select(x => x.Trim().TrimStart('\uFEFF')).ToArray();
        var columns = Header.Split(',');
        if (!header.SequenceEqual(columns, StringComparer.OrdinalIgnoreCase) && !header.SequenceEqual(columns.Take(7), StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use the supplied seven- or nine-column import template.");
        var pending = new Dictionary<string, Draft>(StringComparer.OrdinalIgnoreCase);
        var skus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cache = new Dictionary<Guid, EffectiveAttributeDto[]>();
        for (int i = 1; i < rows.Length; i++)
        {
            try
            {
                var row = rows[i];
                if (row.Length != header.Length)
                    throw new InvalidOperationException($"Expected {header.Length} columns.");
                var name = Need(row[0], "Product name");
                var sku = Need(row[3], "SKU");
                var category = categories.SingleOrDefault(x => x.Data.IsActive && Eq(CategoryPath(x, categories), row[1])) ?? throw new InvalidOperationException("Unknown category path.");
                var brand = brands.SingleOrDefault(x => x.Data.IsActive && Eq(x.Data.Name, row[2])) ?? throw new InvalidOperationException("Unknown brand.");
                if (!decimal.TryParse(row[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var mrp) || !decimal.TryParse(row[5], NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || !int.TryParse(row[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty))
                    throw new InvalidOperationException("Invalid numeric values.");
                if (mrp <= 0 || price < 0 || price > mrp || qty < 0)
                    throw new InvalidOperationException("Invalid MRP, selling price or quantity.");
                if (!skus.Add(sku))
                    throw new InvalidOperationException("Duplicate SKU.");
                if (!cache.TryGetValue(category.Id, out var maps))
                {
                    maps = await loadAttributes(category.Id);
                    cache[category.Id] = maps;
                }

                var specs = new List<SpecificationInput>();
                var options = new List<VariantOptionInput>();
                foreach (var pair in Assignments(row.Length == 9 ? row[7] : ""))
                {
                    var a = maps.SingleOrDefault(x => !x.IsVariantAxis && Eq(x.Code, pair.Key)) ?? throw new InvalidOperationException("Unknown specification: " + pair.Key);
                    switch (a.InputType)
                    {
                        case CatalogAttributeType.Dropdown:
                        case CatalogAttributeType.Color:
                        case CatalogAttributeType.MultiSelect:
                            var values = a.InputType == CatalogAttributeType.MultiSelect ? pair.Value.Split('|', StringSplitOptions.TrimEntries) : [pair.Value];
                            foreach (var value in values)
                                specs.Add(new(a.AttributeId, AttributeValueId: Resolve(a, value)));
                            break;
                        case CatalogAttributeType.Number:
                        case CatalogAttributeType.Measurement:
                            if (!decimal.TryParse(pair.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                                throw new InvalidOperationException("Invalid number for " + a.Name);
                            specs.Add(new(a.AttributeId, NumberValue: number));
                            break;
                        case CatalogAttributeType.Boolean:
                            var flag = pair.Value.Trim().ToLowerInvariant() switch
                            {
                                "yes" or "true" or "1" => true,
                                "no" or "false" or "0" => false,
                                _ => throw new InvalidOperationException("Use Yes or No for " + a.Name)};
                            specs.Add(new(a.AttributeId, BooleanValue: flag));
                            break;
                        default:
                            specs.Add(new(a.AttributeId, TextValue: pair.Value));
                            break;
                    }
                }

                foreach (var pair in Assignments(row.Length == 9 ? row[8] : ""))
                {
                    var a = maps.SingleOrDefault(x => x.IsVariantAxis && Eq(x.Code, pair.Key)) ?? throw new InvalidOperationException("Unknown variant axis: " + pair.Key);
                    options.Add(new(a.AttributeId, Resolve(a, pair.Value)));
                }

                var sorted = specs.OrderBy(x => x.AttributeId).ThenBy(x => x.AttributeValueId).ToArray();
                var key = $"{category.Id}:{brand.Id}:{name}";
                if (!pending.TryGetValue(key, out var draft))
                {
                    var slug = Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
                    if (slug.Length == 0 || slug.Length > 220)
                        throw new InvalidOperationException("Product name must generate a valid ASCII slug.");
                    draft = new(name, slug, category.Id, brand.Id, sorted, []);
                    pending.Add(key, draft);
                }
                else if (!draft.Specs.SequenceEqual(sorted))
                    throw new InvalidOperationException("Specifications must match across SKU rows.");
                draft.Variants.Add(new(null, sku, mrp, price, 0, options, OpeningQuantity: qty));
            }
            catch (InvalidOperationException e)
            {
                throw new InvalidOperationException($"Row {i + 1}: {e.Message}");
            }
        }

        return new(pending.Values.Select(p => new ProductInput(p.Name, p.Slug, p.Brand, "", p.Category, [p.Category], p.Specs, p.Variants, [], CatalogProductStatus.Draft)).ToArray());
    }

    private static Guid Resolve(EffectiveAttributeDto a, string value) => a.Values.SingleOrDefault(v => v.Data.IsActive && Eq(v.Data.Value, value))?.Id ?? throw new InvalidOperationException($"Unknown option '{value}' for {a.Name}.");
    private static IEnumerable<KeyValuePair<string, string>> Assignments(string input)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in input.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int index = field.IndexOf('=');
            if (index <= 0 || index == field.Length - 1)
                throw new InvalidOperationException("Use attribute-code=value.");
            var key = field[..index].Trim();
            var value = Need(field[(index + 1)..], "Attribute value");
            if (!seen.Add(key))
                throw new InvalidOperationException("Duplicate attribute " + key);
            yield return new(key, value);
        }
    }

    private static List<string[]> Parse(string text)
    {
        var result = new List<string[]>();
        var row = new List<string>();
        var value = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '"')
            {
                if (quoted && i + 1 < text.Length && text[i + 1] == '"')
                {
                    value.Append('"');
                    i++;
                }
                else
                    quoted = !quoted;
            }
            else if (ch == ',' && !quoted)
            {
                row.Add(value.ToString());
                value.Clear();
            }
            else if ((ch == '\n' || ch == '\r') && !quoted)
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                row.Add(value.ToString());
                result.Add(row.ToArray());
                row.Clear();
                value.Clear();
                if (result.Count > 501)
                    throw new InvalidOperationException("Maximum 500 data rows.");
            }
            else
                value.Append(ch);
        }

        if (quoted)
            throw new InvalidOperationException("Unclosed CSV quote.");
        if (row.Count > 0 || value.Length > 0)
        {
            row.Add(value.ToString());
            result.Add(row.ToArray());
        }

        return result;
    }
}
