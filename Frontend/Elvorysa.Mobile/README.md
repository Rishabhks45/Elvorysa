# ELVORYSA mobile — Phase 1 increment
Base audited: 3e47d23402b9224451e543718839fa12d99fe870.
Existing .NET 10 MAUI Android/iOS project extended; no backend, database, web or WASM changes.
Reuse Contracts, ApiClient and UI references. CustomerSession uses SecureStorage for refresh credentials, a serialized refresh gate, and customer-only sign-in. Typed API transport uses HTTPS and no redirects. Mobile routes include API-backed home, searchable/paged catalog, account sign-in/registration/password reset, and read-only bag/wishlist. No fake business data.

## Build and run
Install .NET 10 SDK and MAUI workloads; Android SDK/JDK or compatible Xcode on macOS.
- dotnet workload restore Frontend/Elvorysa.Mobile/Elvorysa.Mobile.csproj
- dotnet build Frontend/Elvorysa.Mobile/Elvorysa.Mobile.csproj -f net10.0-android
- On macOS: dotnet build Frontend/Elvorysa.Mobile/Elvorysa.Mobile.csproj -f net10.0-ios -p:RuntimeIdentifier=iossimulator-arm64
- Override the existing API origin at build time with -p:ElvorysaApiBaseUrl=https://your-api-host/ (HTTPS only).
The existing Core solution deliberately excludes MAUI; its build does not validate the mobile app.

## Audit and remaining work
- AuthController and AuthSetup already provide JWT/session checks, register/login, refresh, reset, logout.
- CatalogController and public CMS expose products, filters, categories, brands, homepage and collections.
- ShoppingController supports cart and wishlist mutations/guest merge; read-only lists in this increment.
- CustomerAccountController, RewardsController, CheckoutController, RazorpayPaymentsController, customer returns and GST endpoints exist.
- Reviews, comparisons and recent views have persistence entities; verify complete workflows before exposing them.
- Next: complete session failure/revocation and concurrency tests, onboarding/deep-linked reset, badges and account-scoped state, native connectivity and safe-area/device verification, shared components where justified, product navigation/detail and shopping mutations. Integrate remaining business flows in later phases. Verify API origin and image URLs on staging. Firebase credentials, payment native SDK choice, iOS signing and Android signing require environment setup.
- This increment is source-only until Android/iOS builds and device/API tests pass. No production readiness claim.
