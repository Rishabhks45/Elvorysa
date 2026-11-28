# ELVORYSA Product and Catalog Management API

Base: /api/v1. All /admin/catalog routes require StaffOnly (Admin or BackofficeUser); public catalog routes allow anonymous calls. Bearer access token is required for staff. Only Admin can view/set cost prices; Backoffice reads null and uses zero for cost price on new variants. Existing cost is preserved on Backoffice writes.

## Master data

For each resource below, GET lists current non-deleted rows, POST creates, PUT /{id} updates, DELETE /{id} archives. Save response: { "id": "<uuid>" }. List returns { id, data } per row.

- /admin/catalog/categories
- /admin/catalog/brands
- /admin/catalog/attributes
- /admin/catalog/attribute-values
- /admin/catalog/category-attributes

Additional endpoints:
- GET /admin/catalog/categories/{id}/effective-attributes
- POST /admin/catalog/categories/{id}/generate-variants

Categories use nested ParentId. Parent cycles are rejected. Attribute mappings inherit from parents; closest category overrides ancestors. Master deactivation/deletion and structural edits are intentionally conservative when referenced by existing products/mappings. Move or archive affected products where applicable; historical attribute dependencies may require a later migration workflow. Choice values belong to their attribute. Dropdown and Color can be SKU axes; use Dropdown values for sizes/volumes (e.g. 30 ml, 50 ml). Measurement is a numeric specification, not a SKU axis in this backend. MultiSelect is specification-only. Only filterable metadata is defined; dynamic storefront attribute filtering is not yet implemented.

## Products

| Method | Path | Purpose |
|---|---|---|
| GET | /admin/catalog/products?q=&brandId=&categoryId=&status=&page=1&pageSize=24 | Filtered paginated admin list (direct category) |
| GET | /admin/catalog/products/{id} | Full admin aggregate |
| POST | /admin/catalog/products | Create product |
| PUT | /admin/catalog/products/{id} | Replace editable aggregate |
| DELETE | /admin/catalog/products/{id} | Soft archive product, deactivate SKUs |
| POST | /admin/catalog/products/import | Atomic typed JSON bulk create |
| POST | /admin/catalog/products/bulk-prices | Atomic percentage selling-price update |
| GET | /categories | Public active categories |
| GET | /brands | Public active brands |
| GET | /products?q=&brandId=&categoryId=&minPrice=&maxPrice=&page=1&pageSize=24 | Public search/category descendants/brand/price |
| GET | /products/{slug} | Public product details, variant options, images, specifications |

Omit unused optional query parameters. ProductStatus: Draft=1, Active=2, Inactive=3. Attribute types: Text=1, Textarea=2, Number=3, Dropdown=4, MultiSelect=5, Color=6, Boolean=7, Measurement=8.

### Create request example (replace UUIDs with real catalog master IDs)

```json
{
  "name": "Rose Lipstick",
  "slug": "rose-lipstick",
  "brandId": "00000000-0000-4000-8000-000000000001",
  "description": "Example product",
  "primaryCategoryId": "00000000-0000-4000-8000-000000000002",
  "categoryIds": ["00000000-0000-4000-8000-000000000002"],
  "specifications": [],
  "variants": [
    {
      "id": null,
      "sku": "ROSE-LIP-001",
      "mrp": 599,
      "sellingPrice": 499,
      "costPrice": 250,
      "options": [],
      "isActive": true,
      "openingQuantity": 20,
      "lowStockThreshold": 5
    }
  ],
  "images": [],
  "status": 1
}
```

Example assumes primary category has no required attributes or SKU axes. Set actual mappings/specs when applicable. Admin can supply cost. Backoffice must supply zero when creating a SKU and may supply zero for existing variants. Existing SKU IDs, normalized SKU and combination are immutable, all existing variants must be supplied when editing; deactivate rather than remove them. Existing stock quantities cannot be edited through product save; openingQuantity must be zero for existing SKUs. New SKUs receive inventory and an Opening ledger entry when quantity > 0. Archival requires no stock/reservations. Product variants use a common axis set, required mapped specs/axes, 1-200 SKU combinations, maximum 12 axes, max 8 images per product. Tax rate is optional but must be active if provided. Catalog images accept HTTPS URLs; binary upload, media hosting, verification of remote assets and storage lifecycle are pending.

### Bulk operations
Import JSON: { "products": [ /* ProductInput objects */ ] }. Up to 500 products and 500 total SKUs, new draft products only. Import is transactional; any failed item rolls back all earlier inserts. Client-side CSV/XLSX parsing/conversion and upload UI must still be integrated; no multipart spreadsheet parser is exposed by the API.

Bulk prices: { "variantIds": ["<uuid>"], "percentage": 10 }. Up to 500 distinct variant IDs; negative percentage decreases price. Each new price is rounded to two decimals away from zero and checked against MRP; all-or-nothing. Cost, MRP and stock are unchanged. No optimistic version check yet: last successful write wins.

## Design and limitations

CQRS/MediatR handlers delegate to ICatalogManagement; persistence uses EF Core with a PostgreSQL transaction-level advisory lock for catalog writes and explicit auditing. Catalog writes serialized against each other; future stock/order writes must use compatible lock ordering and/or row locks. DB unique/FK/check violations map to 409 without leaking internals. Association rows without dependent records are replaced atomically; product masters and variants use archival/deactivation. Existing demo storefront/admin screens have not been migrated to use these clients; no database migration needed for these endpoints.

Shared ElvorysaClient exposes public read APIs and CatalogAdminApiClient exposes staff APIs using per-request bearer headers. API consumers handle refresh coordination. No arbitrary remote fetch is performed for image URLs.

## Verification

Tests added: rule checks for Cartesian combinations, max count, duplicate axes, money precision, unsafe URLs, invalid product, HTTP authorization and pagination/price validation before DB. AuthTestFactory substitutes an auth service; these are not real PostgreSQL integration tests.

Before release: run dotnet build Elvorysa.Core.slnx and dotnet test Elvorysa.Core.slnx. Apply verified migration on a disposable PostgreSQL DB and test master dependencies, hierarchy cycles, effective mappings, specification type/required validation, duplicate SKU/barcode, product update with existing variants, rollback on invalid import or price update, inventory opening entry and role-specific cost handling. Verify SQL projection translation and concurrent writes. No compilation, tests, DB, or browser execution performed in the authoring environment.
