namespace Elvorysa.Contracts;

public enum CatalogProductStatus { Draft = 1, Active = 2, Inactive = 3 }
public enum CatalogAttributeType { Text = 1, Textarea, Number, Dropdown, MultiSelect, Color, Boolean, Measurement }

public sealed record CategoryInput(string Name, string Slug, Guid? ParentId = null, string? Description = null, string? ImageUrl = null, int DisplayOrder = 0, bool IsActive = true);
public sealed record BrandInput(string Name, string Slug, string? Description = null, string? LogoUrl = null, bool IsFeatured = false, bool IsActive = true);
public sealed record AttributeInput(string Name, string Code, CatalogAttributeType InputType, string? Unit = null, bool IsActive = true);
public sealed record AttributeValueInput(Guid AttributeId, string Value, string? ColorCode = null, int DisplayOrder = 0, bool IsActive = true);
public sealed record CategoryAttributeInput(Guid CategoryId, Guid AttributeId, bool IsRequired = false, bool IsFilterable = false, bool IsVariantAxis = false, int DisplayOrder = 0);
public sealed record CategoryAdminDto(Guid Id, CategoryInput Data);
public sealed record BrandAdminDto(Guid Id, BrandInput Data);
public sealed record AttributeAdminDto(Guid Id, AttributeInput Data);
public sealed record AttributeValueAdminDto(Guid Id, AttributeValueInput Data);
public sealed record CategoryAttributeAdminDto(Guid Id, CategoryAttributeInput Data);
public sealed record EffectiveAttributeDto(Guid AttributeId, string Name, string Code, CatalogAttributeType InputType, string? Unit, bool IsRequired, bool IsFilterable, bool IsVariantAxis, int DisplayOrder, IReadOnlyList<AttributeValueAdminDto> Values);

public sealed record SpecificationInput(Guid AttributeId, Guid? AttributeValueId = null, string? TextValue = null, decimal? NumberValue = null, bool? BooleanValue = null);
public sealed record VariantOptionInput(Guid AttributeId, Guid AttributeValueId);
public sealed record VariantInput(Guid? Id, string Sku, decimal Mrp, decimal SellingPrice, decimal CostPrice, IReadOnlyList<VariantOptionInput> Options, string? Barcode = null, bool IsActive = true, int OpeningQuantity = 0, int LowStockThreshold = 5, decimal? WeightGrams = null, decimal? LengthCm = null, decimal? WidthCm = null, decimal? HeightCm = null);
public sealed record ProductImageInput(string ImageUrl, string? VariantSku = null, string? AltText = null, bool IsPrimary = false, int DisplayOrder = 0);
public sealed record ProductInput(string Name, string Slug, Guid BrandId, string Description, Guid PrimaryCategoryId, IReadOnlyList<Guid> CategoryIds, IReadOnlyList<SpecificationInput> Specifications, IReadOnlyList<VariantInput> Variants, IReadOnlyList<ProductImageInput> Images, CatalogProductStatus Status = CatalogProductStatus.Draft, string? Ingredients = null, string? Benefits = null, string? HowToUse = null, string? Warnings = null, string? HsnCode = null, Guid? TaxRateId = null, string? MetaTitle = null, string? MetaDescription = null, int? ReturnWindowDays = null);
public sealed record VariantAdminDto(Guid Id, string Sku, decimal Mrp, decimal SellingPrice, decimal? CostPrice, IReadOnlyList<VariantOptionInput> Options, string? Barcode, bool IsActive, int Quantity, int ReservedQuantity, int AvailableQuantity, int LowStockThreshold, decimal? WeightGrams, decimal? LengthCm, decimal? WidthCm, decimal? HeightCm);
public sealed record ProductAdminDto(Guid Id, string Name, string Slug, Guid BrandId, string Description, Guid PrimaryCategoryId, IReadOnlyList<Guid> CategoryIds, IReadOnlyList<SpecificationInput> Specifications, IReadOnlyList<VariantAdminDto> Variants, IReadOnlyList<ProductImageInput> Images, CatalogProductStatus Status, string? Ingredients, string? Benefits, string? HowToUse, string? Warnings, string? HsnCode, Guid? TaxRateId, string? MetaTitle, string? MetaDescription, int? ReturnWindowDays = null);
public sealed record ProductAdminSummary(Guid Id, string Name, string Slug, Guid BrandId, CatalogProductStatus Status, int VariantCount,Guid? PrimaryCategoryId=null,string? ImageUrl=null,decimal? MinPrice=null,decimal? MaxPrice=null,int Quantity=0);
public sealed record CatalogAdminSearch(string? Query = null, Guid? BrandId = null, Guid? CategoryId = null, CatalogProductStatus? Status = null, int Page = 1, int PageSize = 24);
public sealed record ProductImportRequest(IReadOnlyList<ProductInput> Products);
public sealed record ProductImportResult(IReadOnlyList<Guid> ProductIds);
public sealed record BulkPriceRequest(IReadOnlyList<Guid> VariantIds, decimal Percentage);
public sealed record BulkPriceResult(int UpdatedCount);
public sealed record VariantAxisInput(Guid AttributeId, IReadOnlyList<Guid> ValueIds);
public sealed record GenerateVariantsRequest(IReadOnlyList<VariantAxisInput> Axes);
public sealed record VariantCombinationDto(string CombinationKey, IReadOnlyList<VariantOptionInput> Options);
public sealed record PublicVariantDetail(Guid Id, string Sku, decimal Mrp, decimal SellingPrice, int AvailableQuantity, IReadOnlyList<VariantOptionInput> Options);
public sealed record PublicSpecificationDto(string Name, string Code, string? Value, decimal? NumberValue, bool? BooleanValue, string? Unit);
public sealed record PublicProductDetail(Guid Id, string Name, string Slug, string Brand, string Description, string? Ingredients, string? Benefits, string? HowToUse, string? Warnings, IReadOnlyList<PublicVariantDetail> Variants, IReadOnlyList<ProductImageInput> Images, IReadOnlyList<PublicSpecificationDto> Specifications, IReadOnlyList<EffectiveAttributeDto> VariantAxes, string? MetaTitle, string? MetaDescription);

public sealed record CatalogSaved(Guid Id);
