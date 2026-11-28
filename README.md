# ELVORYSA — architecture foundation

.NET 10 modular monolith, separate ASP.NET Core API, PostgreSQL, Blazor Web App (Interactive Auto with default prerendering), MAUI Blazor Hybrid foundation. Admin and Customer remain in one web application. Existing 69 routed Razor page files and assets are migrated as a demo; their internal GlowBeauty namespace and many GLOW UI labels remain for compatibility. Backend JWT authentication source is implemented; the migrated UI still uses demo authentication/data and no production checkout.

## Run on Windows (without MAUI workloads)
```powershell
dotnet restore Elvorysa.Core.slnx
dotnet build Elvorysa.Core.slnx
dotnet test Elvorysa.Core.slnx --no-build
```
Set the JWT signing key before starting the API; see [authentication setup](docs/AUTHENTICATION.md).

In two terminals:
```powershell
dotnet run --project Backend/Elvorysa.Api
dotnet run --project Frontend/Elvorysa.Web
```
API: http://localhost:5081/api/v1/health  
Web: http://localhost:5080  
Prerendered API check: http://localhost:5080/api-status  
Development OpenAPI: http://localhost:5081/openapi/v1.json

## Database
Set your actual local PostgreSQL password using user secrets. Do not commit credentials:
```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=elvorysa_db;Username=postgres;Password=YOUR_LOCAL_PASSWORD" --project Backend/Elvorysa.Api
```
The EF model now covers 63 business tables. The initial PostgreSQL migration and frozen snapshot are committed but not executed. Review the SQL and verify model differences on a disposable database; do not apply to an existing schema without reconciliation. See [database guide](docs/DATABASE.md).
```powershell
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef migrations has-pending-model-changes --project Backend/Elvorysa.Persistence --startup-project Backend/Elvorysa.Api
# Review migration script before applying
dotnet ef database update --project Backend/Elvorysa.Persistence --startup-project Backend/Elvorysa.Api
```
The API health endpoint does not check database connectivity. Catalog endpoints require migrated tables and data.

## Frontend
Both Web hosts register the same demo services and API client. Interactive Auto chooses server or WebAssembly for a rendering session; it does not live-migrate state. API status uses PersistentState for public response data only. Existing catalogue, cart, admin records and demo identity are still scoped to the current runtime. Do not put secrets or production authorization in Web.Client. Backend JWT policies exist; browser/mobile secure token storage, UI authentication and DTO-based data integration are pending.
Demo staff: admin@glowbeauty.com / Admin@123; backoffice@glowbeauty.com / Backoffice@123. Fictional demo details only.
Tailwind: run npm install and npm run css:watch from Frontend/Elvorysa.Web. Update API base URL in both Web/appsettings.json and Web.Client/wwwroot/appsettings.json when deploying; configure CORS for actual origin.

## Mobile
The full Elvorysa.slnx includes MAUI. Install .NET 10 MAUI workloads and Android SDK; iOS requires macOS/Xcode. Mobile has a placeholder home and shared API client, not a port of customer shopping flows. Configure the actual HTTPS API URL before connecting. Use Core solution for builds without mobile workloads.

## Status
Source migration and architecture scaffold only. Build, tests, browser runtime, MAUI and database connectivity have not been executed. The legacy branch remains available. See docs/ARCHITECTURE.md for decisions and remaining work.

## Catalog API
Product/catalog master management, SKU/product CRUD, opening inventory, typed JSON import, bulk selling-price changes, and public details/list filters are implemented in source. See [catalog API](docs/CATALOG_API.md). Actual database and UI integration tests are pending.

## Inventory API
SKU quantities, idempotent manual adjustments, thresholds, low-stock listing, ledger and Admin-only valuation are implemented in source. Internal order stock services are ready for later order/return orchestration. See [inventory API](docs/INVENTORY_API.md). Database/runtime checks and UI wiring are pending.

## Razorpay configuration
Separate encrypted Test/Live credentials in payment_gateway_configurations. See [setup](docs/RAZORPAY_CONFIGURATION.md). Added migration and webhook inbox migration increase business table count to 65; no real keys or payment processing configured.

Razorpay webhook ingestion and event history are available in source; see [webhook setup](docs/RAZORPAY_WEBHOOKS.md). Reconciliation and live checkout remain pending.

Business APIs now use attribute-routed MVC controllers and a common response envelope. See [Controller API](docs/CONTROLLER_API.md).
