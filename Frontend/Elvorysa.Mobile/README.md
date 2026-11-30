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

## Phase 6 native increment
- Local guest bag snapshots persist until sign-in, when they are bound to the active session in memory and removed from the anonymous cache. Merge retries during that session use the existing idempotent server merge. A process kill during merge can lose unmerged guest lines; authenticated cart remains server-authoritative.
- Recently viewed public catalog snapshots persist per customer or guest; clear-history action and account transition cleanup included. Snapshot prices/stock are not authoritative.
- Native camera/gallery feed the existing square cropper. Permissions are requested by the OS/MAUI picker. Test Android legacy permission behavior, iOS HEIC handling, interrupted picker recovery and actual photo capture on devices.
- Native share sheet shares a trusted HTTPS product URL. Custom scheme elvorysa://product/{slug} or elvorysa://collections/{slug} accepts only public catalog paths; no payment/auth deep links. Verified Android App Links and iOS Universal Links require deployed association files and signing identities.
- Connectivity banner and reconnect/resume refresh of authenticated shopping state; safe pull-to-refresh for read-only home/category/brand/collection/offer lists. No automatic order/payment mutation on resume. Android back navigation uses internal route history.
- Pending: real biometric credential unlock, Firebase/APNs registration and backend token management, native Razorpay SDK integration, verified HTTPS app links, interrupted media recovery, comprehensive offline catalog cache, and physical device QA. No credentials or payment secrets committed.

## Phase 7 release candidate gates
- CI pins the iOS job to .NET SDK/workload set 10.0.401 and Xcode 26.6 with iOS 26.5 runtime (Microsoft macios 26.5.10318). Android debug build, unit tests and rebuild precede APK/AAB release-candidate build. CI artifacts are not production-signed; never publish them as a store release.
- For a real Android release, configure the organization's signing keystore through protected CI secrets/environment; use a secure local signing procedure or isolated release pipeline. Never commit the keystore or credentials. iOS device distribution requires the Apple team, certificate, provisioning profile, entitlements and an archive on macOS; the simulator job is not distribution signing.
- Staging gate: verify configured API/store origins, real catalog media, session rotation/revocation, account switch, guest merge, address changes, rewards, quote revalidation, duplicate request handling, failed and successful Razorpay test payments, refund allocation, returns, GST sharing, permission denials, offline/reconnect, deep links, back navigation and screen layout on physical Android/iOS devices. No real-money transactions in CI.
- Remaining blockers: biometric protected credential implementation, Firebase/APNs and backend push registration, native Razorpay binding, verified HTTPS link association, durable guest merge recovery, independent performance profiling and full device/sandbox regression. Build status and store readiness are separate.

## Remaining-development hardening increment
- Correct MAUI connectivity accessor is Connectivity.Current. iOS workload selection is pinned through global.json only; do not repeat --version in the install command.
- Guest merge retries use a bounded, single-record journal with pending owner identity and separate anonymous bag. Restart restores only the original customer's pending merge, and explicit sign-out clears bound entries. Cache writes are best-effort; server cart remains authoritative. Reorder uses existing max-quantity merge semantics (not additive) and reports unavailable items; bundle reorder remains a fresh bundle purchase.
- Customer returns now include recorded refund method, amount, status and completion date from existing refund records. Existing customer ownership policy applies. Mixed-tender split is shown via issued credit notes. Deploy updated API/contracts with the mobile app; no schema migration needed.

## Public offline catalog and navigation audit
- Previously fetched homepage, public catalog results, filters, product details, categories, brands, collections and offers can be read while the OS reports offline. Cache is scoped to API origin, with seven-day expiry, 80 entries, 1 MiB per entry and 16 MiB total. Online requests always use the server; stale results are not used to hide online errors. Private customer responses, reviews, payment data and credentials are excluded. Images still depend on the platform WebView cache; a complete offline media library is not included.
- CI checks duplicate declared routes and literal internal navigation links; dynamic links, actual page rendering, accessibility and device interactions still require QA.

## Native integration increment
- Biometric restore is opt-in from Settings, uses the OS prompt via Plugin.Maui.Biometric, and gates cold-start reading of the saved refresh credential. Password sign-in or explicit local session removal remains possible. This is an application-level gate, NOT a cryptographically biometric-bound key, continuous app lock, or a new backend authentication method. Validate both platforms on physical devices, including denial, lockout, enrollment changes and password recovery.
- Firebase is opt-in at build time with -p:ElvorysaEnableFirebase=true. Supply the real project google-services.json and GoogleService-Info.plist (ignored by git), enable Apple's push capability, configure signed aps-environment entitlement and APNs key in Firebase. The normal build remains unconfigured. Device registration is for general announcements only; private order notifications require authenticated backend token registration, rotation/revocation, consent and sender integration. Do not publish private data via topics. Test configured builds separately and verify permissions and foreground/background delivery.
- Native Razorpay typed transport and coordinator are wired to the existing authenticated create-order/verify/status endpoints. No native SDK adapter is registered: the existing trusted HTTPS browser handoff remains the active implementation. A real Android/iOS binding is required, followed by sandbox success, failure, cancellation, interrupted callback and webhook reconciliation testing. Never put the gateway secret in the app, or mark payment paid from a local callback. No live charge was attempted.

## Customer push notification delivery
- Apply migration 20261201000100_AddPushDevices on the intended environment before deploying the API. Device registrations are authenticated customer commands and bind to the live refresh-token session; token rotation preserves the binding, while revoked/expired sessions are excluded by the sender. Token sync runs on app resume/reconnect. Sign-out attempts device unregister; local-only sign-out cannot guarantee remote revocation.
- Server push is disabled by default. Configure PushNotifications__Enabled=true and PushNotifications__ProjectId, then provision Google Application Default Credentials with the Firebase Cloud Messaging send permission in the backend environment. Do not ship service-account credentials in the mobile app or Git. Enable real Firebase builds only after Android/iOS provider configuration and APNs setup. The worker sends generic messages only for committed order/payment/shipment/refund events, queues by event/device/generation, drops invalid registrations, and avoids automatic replay of ambiguous deliveries. FCM acceptance is not proof of device delivery.

## Verified web links
- Android HTTPS filters request verification only for the canonical elvorysa.com product/collection paths. iOS handles public browsing activities and has an optional AssociatedDomains.entitlements template. WebServer association endpoints return 404 until valid release identifiers are configured; do not add debug fingerprints to the production domain.
- Set MobileLinks__AndroidFingerprints__0 to the Play App Signing SHA-256 certificate fingerprint (colon-separated), and MobileLinks__AppleTeamId to the 10-character Apple team ID on the storefront host. For iOS use -p:ElvorysaEnableVerifiedLinks=true with the correct signed provisioning profile. If Firebase is enabled, supply a combined entitlement file with the associated domain and appropriate aps-environment via CodesignEntitlements. Verify HTTPS JSON responses without redirects and install the signed apps on real devices. No verification status is asserted by CI alone.

## Public raster image cache
- Catalog images hosted on the configured API origin under /uploads/products or /uploads/cms can be cached (PNG/JPEG/WebP only). Three concurrent downloads, 512 KiB per image, 100 files / 32 MiB total, 12-hour online freshness and seven-day offline expiry. No credentials, avatars, SVG, redirects or third-party media are cached. Large images fall back to ordinary WebView loading online; this is not a full offline media library. Profile photos remain on the authenticated path. Unit tests cover reuse, expiry, unsupported routes and payload bounds. Device memory/performance profiling remains a release gate.

## iOS biometric credential protection increment
- On iOS, enabling biometric restore migrates the refresh credential from MAUI SecureStorage to a device-only Keychain item using WhenPasscodeSetThisDeviceOnly and BiometryCurrentSet. The preference is not the security boundary. Token rotation writes the protected item, not the ordinary store. A failed protected read cannot fall back to ordinary storage. Changing enrolled biometrics requires password sign-in; successful password sign-in resets prior local biometric configuration. Legacy enabled iOS sessions migrate after a successful biometric restore. Android still uses application-level biometric presence gating, not a biometric-bound Keystore key.
- Actual Keychain prompts, rotation, biometric enrollment change, cancellation and offline logout must be verified on physical iOS devices before release. Simulator build success alone is not device-security validation.

## Android biometric credential protection increment
- Android 11/API 30+ newly enabled biometric restore generates an Android Keystore RSA key with auth-per-use strong biometrics and enrollment-change invalidation. Only the public key encrypts refresh-token rotations; private-key decryption is attached to the OS BiometricPrompt CryptoObject. The credential is removed from ordinary SecureStorage only after a test decryption succeeds. No protected-read fallback is allowed. Older Android versions and existing legacy Android opt-ins retain the presence gate; disable and re-enable to enroll the new storage. Hardware backing depends on the device and is not asserted. Physical devices must verify enrollment changes, lockout, cancellation and token rotation.
