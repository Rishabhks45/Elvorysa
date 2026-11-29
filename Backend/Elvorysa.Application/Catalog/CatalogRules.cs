using System.Text.RegularExpressions;
using Elvorysa.Contracts;
using FluentValidation;

namespace Elvorysa.Application.Catalog;

public static class CatalogRules
{
    public static string Required(string? value, int max, string field)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max) throw new CatalogException($"{field} is required (max {max} characters).");
        return value.Trim();
    }
    public static string? Optional(string? value, int max, string field) => string.IsNullOrWhiteSpace(value) ? null : Required(value, max, field);
    public static string Slug(string? value, int max)
    {
        var slug = Required(value, max, "Slug").ToLowerInvariant();
        if (!Regex.IsMatch(slug, "^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)) throw new CatalogException("Slug must contain letters, digits and single hyphens.");
        return slug;
    }
    public static string Code(string? value) => Required(value, 100, "Code").ToUpperInvariant();
    public static string Sku(string? value) => Required(value, 100, "SKU").ToUpperInvariant();
    public static string? ImageUrl(string? value)
    {
        var url = Optional(value, 2048, "Image URL");
        if (url is not null && Regex.IsMatch(url, @"^/uploads/products/[a-z0-9]+(?:-[a-z0-9]+)*/[1-4]\.webp$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50))) return url;
        if (url is not null && (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) || parsed.Scheme != "https" || !string.IsNullOrEmpty(parsed.UserInfo)))
            throw new CatalogException("Image URLs must be absolute HTTPS URLs.");
        return url;
    }
    public static void Require(bool condition, string message, int status = 400)
    {
        if (!condition) throw new CatalogException(message, status);
    }
    public static bool ChoiceType(CatalogAttributeType type) => type is CatalogAttributeType.Dropdown or CatalogAttributeType.MultiSelect or CatalogAttributeType.Color;
    public static bool AxisType(CatalogAttributeType type) => type is CatalogAttributeType.Dropdown or CatalogAttributeType.Color;
    public static bool Money(decimal amount) => amount >= 0 && amount <= 9999999999999999.99m && decimal.Round(amount, 2) == amount;
    public static bool Measure(decimal? value) => value is null || (value >= 0 && value <= 99999999999999.9999m && decimal.Round(value.Value, 4) == value.Value);
    public static string CombinationKey(IEnumerable<VariantOptionInput> options)
    {
        // Value UUIDs are globally unique and the composite FK binds each to its
        // attribute. Value IDs alone fit the 500-character schema (max 12 axes).
        var list = options.OrderBy(x => x.AttributeId).ToArray();
        Require(list.Length <= 12 && list.Select(x => x.AttributeId).Distinct().Count() == list.Length && list.All(x => x.AttributeId != Guid.Empty && x.AttributeValueId != Guid.Empty), "Invalid or duplicate variant axes.");
        return list.Length == 0 ? "DEFAULT" : string.Join("-", list.Select(x => x.AttributeValueId.ToString("N")));
    }

    public static IReadOnlyList<VariantCombinationDto> Generate(IReadOnlyList<VariantAxisInput> axes)
    {
        Require(axes is not null && axes.Count <= 12, "Maximum 12 variant axes.");
        var rows = new List<IReadOnlyList<VariantOptionInput>> { Array.Empty<VariantOptionInput>() };
        var seen = new HashSet<Guid>();
        foreach (var axis in axes!)
        {
            if(axis is null)throw new CatalogException("Axis is required.");
            Require(axis.AttributeId != Guid.Empty && seen.Add(axis.AttributeId) && axis.ValueIds is { Count: > 0 } && axis.ValueIds.Distinct().Count() == axis.ValueIds.Count && axis.ValueIds.All(x => x != Guid.Empty), "Invalid or duplicate axis values.");
            Require((long)rows.Count * axis.ValueIds.Count <= 200, "Maximum 200 variant combinations.");
            rows = rows.SelectMany(row => axis.ValueIds.Select(value => (IReadOnlyList<VariantOptionInput>)row.Append(new VariantOptionInput(axis.AttributeId, value)).ToArray())).ToList();
        }
        return rows.Select(row => new VariantCombinationDto(CombinationKey(row), row)).ToArray();
    }
}

public sealed class ProductInputValidator : AbstractValidator<ProductInput>
{
    public ProductInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(220);
        RuleFor(x => x.BrandId).NotEmpty();
        RuleFor(x => x.PrimaryCategoryId).NotEmpty();
        RuleFor(x => x.Description).NotNull().MaximumLength(50000);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.CategoryIds).NotNull().Must(x => x is { Count: > 0 and <= 50 }).WithMessage("Select 1-50 categories.");
        RuleFor(x => x.Specifications).NotNull().Must(x => x is { Count: <= 200 });
        RuleFor(x => x.Variants).NotNull().Must(x => x is { Count: > 0 and <= 200 }).WithMessage("Provide 1-200 variants.");
        RuleFor(x => x.Images).NotNull().Must(x => x is { Count: <= 8 }).WithMessage("Maximum 8 product images.");
    }
}
public sealed class AdminCatalogSearchValidator : AbstractValidator<CatalogAdminSearch>
{
    public AdminCatalogSearchValidator()
    {
        RuleFor(x => x.Query).MaximumLength(200);
        RuleFor(x => x.Page).InclusiveBetween(1, 10000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Status).Must(x => !x.HasValue || Enum.IsDefined(x.Value));
    }
}
