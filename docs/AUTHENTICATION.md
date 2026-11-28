# ELVORYSA authentication

Backend JWT bearer authentication for shared web/mobile API. Existing Razor login, registration and account pages still use demo state. No production browser session storage, BFF, MAUI SecureStorage or UI wiring is included in this phase.

## API endpoints

| Method | Route | Access |
|---|---|---|
| POST | /api/v1/auth/register | Anonymous; always creates Customer |
| POST | /api/v1/auth/login | Anonymous |
| POST | /api/v1/auth/refresh-token | Valid refresh secret |
| POST | /api/v1/auth/forgot-password | Anonymous; SMTP required |
| POST | /api/v1/auth/reset-password | Valid one-time reset secret |
| GET | /api/v1/auth/me | Authenticated |
| POST | /api/v1/auth/logout | Authenticated session |
| POST | /api/v1/auth/logout-all | Authenticated user |
| GET | /api/v1/admin/auth/me | Admin, BackofficeUser |
| POST | /api/v1/admin/auth/users/{userId}/revoke-sessions | Admin only |

CustomerOnly and VerifiedCustomer policies are also defined for future customer APIs. StaffOnly does not authorize admin-only financial reports, settings, staff management, payments or refund approvals; future endpoints must apply the narrower policy explicitly. A fallback authorization policy requires authentication for new endpoints unless explicitly marked AllowAnonymous. Public health/catalog and development OpenAPI are explicitly anonymous. Future admin and customer APIs must still apply the specific role policy.

## Local configuration

Apply the verified database migration first. From repo root, set PostgreSQL credentials as documented in DATABASE.md. Generate an independent, cryptographically random signing key; never commit it or share it with the browser/mobile client.

```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:SigningKey" $key --project Backend/Elvorysa.Api
Remove-Variable key,bytes
dotnet run --project Backend/Elvorysa.Api
```

JWT startup validation fails closed without a valid key. Defaults: 15-minute access token, 7-day absolute refresh session, HS256 with issuer/audience validation. Production should use a secret manager, planned key rotation and TLS. Local HTTP is development-only; enforce TLS at ingress before accepting credentials. The API also refuses non-HTTPS auth requests outside Development. If deployed behind a proxy, configure trusted forwarded-header handling at the hosting layer before enabling HTTPS enforcement. Do not blindly trust forwarded IP or scheme headers.

## Bootstrap initial administrator

No default password or hardcoded administrator is seeded. After applying migrations, explicitly set bootstrap credentials locally (do not paste real passwords into shared scripts or logs). PowerShell:

```powershell
$env:BootstrapAdmin__Email = Read-Host "Administrator email"
$env:BootstrapAdmin__Password = Read-Host "Administrator password (12+ characters)" -MaskInput
dotnet run --project Backend/Elvorysa.Api -- --bootstrap-admin
Remove-Item Env:BootstrapAdmin__Email,Env:BootstrapAdmin__Password
```

Run with PowerShell 7.2+ for MaskInput. This is a CLI operation, not a public setup endpoint; it creates at most one initial Admin, uses an advisory transaction lock, and refuses if any administrator already exists. Provisioning backoffice staff and admin recovery are future features.

## Token and account security

- Customer registration accepts no role or verification flags. Email normalized and unique, passwords 12-128 characters; Identity PasswordHasher PBKDF2 with 210,000 iterations, random salt and rehash support. Never return password hashes.
- Five failed logins lock the account for 15 minutes and revoke active sessions. Generic login errors. In-process per-IP rate limits, separate reset limit and per-account reset cooldown. Distributed deployments need shared rate limiting; lockout and mail delivery timing may still reveal account existence. Registration duplicate returns 409.
- 256-bit random opaque refresh/reset secrets; only SHA-256 hashes stored. Refresh tokens rotate under a PostgreSQL row lock; replacement retains the original absolute expiry. Old access tokens stop working on rotation. Reuse of an unexpired rotated token revokes all sessions for that account. Clients MUST coordinate refresh across concurrent requests/tabs and never automatically retry a refresh request with the old token after ambiguous failure.
- Each authenticated request checks the session, role, verification state, user active/deleted status and lockout in DB. Logout, logout-all, password reset and administrator session revocation invalidate sessions immediately for subsequent requests. In-flight requests are not cancelled. Adds a DB query to every protected request.
- Password reset secret expires after 30 minutes; one-time, previous reset secrets invalidated. Successful reset revokes all sessions and proves mailbox ownership. Registration does not verify email independently; sensitive customer operations should use VerifiedCustomer until email verification is implemented. 2FA is not implemented; accounts flagged as 2FA-enabled cannot authenticate through this flow.
- Password reset endpoint returns the same accepted response for eligible and unknown emails when configured. No token in the API response or logs. Mail failure is logged only as a generic warning. SMTP is synchronous after commit; no durable mail queue or retry worker, and response timing can differ. A failed mail delivery can be retried by requesting a new link after cooldown.
- Auth audit events avoid secrets. Do not enable EF sensitive-data logging, log authentication request bodies, Authorization headers or SMTP links.
- The shared AuthApiClient sends bearer headers per request, not on shared HttpClient defaults. It does not persist or automatically rotate tokens. For web use a same-origin BFF/HttpOnly Secure SameSite cookie session with antiforgery and server-side token storage; do not place refresh tokens in localStorage. For MAUI use SecureStorage and single-flight refresh. Prerendered state must never contain credentials or tokens.

## SMTP password reset

Disabled by default, returning 503 for valid forgot-password requests until configured. Set these values via user secrets or deployment secret store:

- SmtpReset:Enabled = true
- SmtpReset:Host, SmtpReset:Port (default 587, STARTTLS)
- SmtpReset:Username, SmtpReset:Password, SmtpReset:From
- SmtpReset:ResetPageUrl = trusted HTTPS reset page URL, without existing query/fragment

The configured frontend must read the token parameter, prevent referrer/analytics leakage, remove it from the address bar, and POST token + newPassword to the API. Current demo reset UI is not wired, so SMTP must remain disabled until a real reset page is deployed.

## Testing

```powershell
dotnet build Elvorysa.Core.slnx
dotnet test Elvorysa.Core.slnx
```

AuthTestFactory supplies a random test-only signing key and substitutes a service double. Endpoint tests cover invalid input, signed/expired/tampered tokens, rejected sessions and Admin/BackofficeUser/Customer policy behavior. Password hasher round-trip is real. They do not prove real DB session rotation or SMTP.

On a disposable migrated PostgreSQL database, additionally test unique-email registration races, login lockout, concurrent refresh/replay, expiry, logout/logout-all, disabled users, role changes, admin revocation, reset token expiry/reuse, reset session revocation and email delivery. All of these runtime checks remain unexecuted in the authoring environment.

## Status

Source implementation only. No application build, package restore, migration, PostgreSQL authentication flow, SMTP delivery or browser/mobile integration verified yet. Do not deploy or use real customer credentials until those checks pass.
