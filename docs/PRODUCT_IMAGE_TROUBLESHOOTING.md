# Product images after photographic pack installation
The Web UI now normalizes exact legacy demo paths (images/name.svg and uploads/catalog-demo/name.svg) to /uploads/catalog-demo/name.webp?v=2. This bypasses old browser caches. The MVC proxy explicitly requests the WebP first from the API, then falls back to SVG without caching the fallback. Custom product image URLs are left alone. No DB migration or price/stock changes.
The 8 supplied WebP files must be physically present in Backend/Elvorysa.Api/wwwroot/uploads/catalog-demo. Remaining four names use existing SVG fallback.
Verify from PowerShell at the repository root:
```powershell
Get-ChildItem .\Backend\Elvorysa.Api\wwwroot\uploads\catalog-demo\*.webp
curl.exe -I http://localhost:5081/uploads/catalog-demo/perfume.webp
curl.exe -s -D - -o NUL "http://localhost:5080/uploads/catalog-demo/perfume.webp?v=2"
```
Both responses should return image/webp. If the API returns 404, verify the extracted directory and API content root. If only the Web response returns SVG or 404, check Web Api:BaseUrl and restart both projects. If the product card still references another URL, inspect the actual stored product image URL. The original asset pack is required separately.
