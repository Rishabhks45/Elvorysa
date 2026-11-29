# Photographic demo assets

The existing database stores `/uploads/catalog-demo/{name}.svg` URLs. The API serves the corresponding WebP when a trusted bundled file exists, otherwise the original SVG. The storefront proxy accepts only the existing allowlisted asset names and bounded SVG/WebP responses. The old database paths, product/category IDs and existing stock/order records are unchanged.

Install the separately supplied optimized asset pack into the repository root, preserving:
- Backend/Elvorysa.Api/wwwroot/uploads/catalog-demo/*.webp
- Frontend/Elvorysa.Web/wwwroot/images/campaigns/*.webp

The homepage has four photographic campaign slots and reuses skincare/makeup photography in the editorial section. Missing banner files use existing bundled images. The generated assets are demo illustrations rendered photorealistically, not verified photographs of inventory. Confirm the package artwork before using these as actual product photos in production.

After adding the asset files, restart the API and Web processes (the image proxy caches for one hour), rebuild/publish both projects and hard-refresh the browser. No migration or reseeding required. Preserve the original SVGs for fallback. Commit the binary assets from the local checkout if they are not yet included in Git.
