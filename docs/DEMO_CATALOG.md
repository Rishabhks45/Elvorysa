# Restore previous demo catalog

Recovered original demo catalog from Catalog.cs and CatalogManagement.cs at 18d2ed8: 12 products, 14 SKUs, 13 categories, six brands, four attributes, six attribute values and four category mappings. Product names, SKU prices, stock quantities and 12 original illustrated SVGs retained. No fabricated reviews, orders, user accounts, sales, payments or discounts restored. Images are API assets under wwwroot/uploads/catalog-demo and the browser retrieves them via an allowlisted same-origin Web proxy. Volume uses Dropdown instead of Measurement (required by current API); shade hex swatches are illustrative. Original cost was zero. No GST or shipping values guessed.

Development only, explicit invocation, requires migrations and active admin. From repo root in PowerShell:
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $env:DemoCatalog__AdminEmail = "admin@elvorysa.com"
    dotnet run --project Backend/Elvorysa.Api -- --seed-demo-catalog
    Remove-Item Env:DemoCatalog__AdminEmail

Catalog service writes auditable records. Existing products by slug skipped, stock not replenished. Compatible existing masters reused; conflicts halt with previously committed rows retained. Do not use on production or real merchant DB. No migration. Checkout remains blocked until actual taxes/shipping configured. General image upload API remains separate. Mobile clients need API base URL for relative image paths.
