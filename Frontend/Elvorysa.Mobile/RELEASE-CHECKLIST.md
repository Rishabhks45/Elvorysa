# ELVORYSA mobile release gates

No release is approved by a source commit alone. Record commit SHA, environment, signed artifact hash, device/OS, expected and observed outcome for each gate.

| Gate | Verification required |
| --- | --- |
| Core and mobile CI | All jobs green on same commit, APK/AAB present, iOS simulator rebuild |
| Database | Backup, staging migration, schema check, rollback plan |
| Auth | Login/register/forgot/reset, refresh rotation, revoke, offline logout, biometric cancellation and enrollment changes |
| Shopping | Guest merge crash/recovery, search, variants, cart/reorder, pricing, filter/review, responsive pages |
| Payment | Staging API in Razorpay Test mode; success, cancellation, failure, duplicate callbacks, lost response, webhook retry, mixed tender and refund; no real charges |
| Push | Separate Firebase-enabled Android/iOS build; real test project, APNs and ADC configured; verify permission denial, registration, rotation, revoked session, foreground/background delivery and generic payload |
| Navigation | Product/collection links on signed devices, association URLs return 200 JSON without redirects; no checkout/account URL intercepted |
| Media | Camera/gallery permissions, crop, PDF share, offline/stale catalog, image loading and memory profiling |
| Security | Native biometric-bound credentials and real Razorpay native bindings still require completion and validation |
| Android release | Protected keystore, Play App Signing, version code increment, signed AAB, internal testing |
| iOS release | Apple team and distribution certificate/profile, signed entitlements, device archive, TestFlight |
| Store review | App privacy/data safety forms, support URL, account deletion policy/workflow, screenshots, age rating, store policy checks |

Use environment-protected secrets. Never commit or transmit private signing keys, Firebase service account credentials or Razorpay secret keys. Store submission is a separate authorized action after all release gates pass.
