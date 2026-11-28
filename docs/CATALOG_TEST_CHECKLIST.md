# Catalog UI smoke test checklist (not executed)
Run dotnet build and dotnet run with .NET 10. Sign in as Admin using README demo credentials. Keep the same browser circuit throughout.
1. Add category Makeup / Test lips / Test lipstick. Verify path and search. Edit the name; attempt to make a child its own ancestor. Verify cycle rejection. Delete a linked parent and verify rejection.
2. Add a brand; edit it; verify duplicate names are rejected.
3. Add a Color attribute with code test_shade and a Dropdown attribute with code test_finish. Add two values for each. Map shade as a variant axis and finish as required specification to Test lipstick. Verify duplicate mappings are rejected.
4. Add product: choose the new brand/category, choose finish, select both shades and generate. Enter unique SKUs, MRP, price, cost, quantity. Upload two small supported images, set primary and assign an image to a SKU. Save and reopen; confirm data is retained. Verify missing required spec, duplicate SKU and price above MRP are rejected. Change the category/axes and regenerate; existing matching SKUs should retain values.
5. Products: search by SKU, filter by category/brand/status, select rows and preview a -10% price change. Apply and verify prices. Try an increase over MRP; verify none changed.
6. Import CSV and XLSX with the provided header and sample values. Test a variant product using the same name/category/brand on two rows, distinct SKUs and VariantOptions test_shade=Rose / test_shade=Nude (use actual created values). Test malformed rows, duplicate SKUs, unknown attributes and invalid prices; verify entire import is rejected.
7. Verify delete confirmation, compact responsive layout, custom dropdown keyboard/outside interactions and image removal.
8. Refresh to confirm documented demo-state limitations. Admin catalog data is not yet connected to the original static customer storefront or legacy inventory module.
