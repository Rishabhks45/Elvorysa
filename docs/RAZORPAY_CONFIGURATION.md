# Razorpay configuration (server only)

Separate payment_gateway_configurations table, one row per Razorpay mode (Test / Live), no secrets in general settings. The added migration takes the model to 64 business tables (65 including EF history), with the original four views. No credentials are seeded. No real gateway requests, mode activation, payment order creation, refunds or webhook endpoints are implemented here.

GET /api/v1/admin/payment-gateways/razorpay lists configured modes, key IDs and secret-presence flags. PUT /api/v1/admin/payment-gateways/razorpay/Test or /Live saves the selected mode. Both require AdminOnly. Body: keyId, keySecret, webhookSecret. Send real credentials only to your own HTTPS API (never chat, logs or Git). Null secret preserves previous value; new or changed key ID requires new secret. A separate webhook secret may be supplied. Key ID prefix must match mode. Responses never contain secrets/ciphertext. Credential storage does not verify provider validity.

AES-256-GCM encrypts API and webhook secrets separately with random nonce and context binding. Keep the separate 32-byte encryption key in backend secret storage, NOT the database, Git, browser or mobile. Generate once for the environment, securely back up the key separately from DB backups. Do not replace it casually: existing credentials require the original key. Production should use managed vault/secret storage, restricted DB access, HTTPS, audited rotation and a dedicated encryption-key rotation process. This implementation uses a single encryption key, not automated key rotation. Razorpay recommends a secure vault for secrets. Never enable request-body logging or EF sensitive-data logging. Do not use a shared admin browser to enter keys until the real secure UI is implemented.

PowerShell, from repo root (local development):
```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "PaymentSecrets:EncryptionKey" $key --project Backend/Elvorysa.Api
Remove-Variable key,bytes
```
Use a different key from JWT. Apply migrations after checking model and build on disposable DB. In production supply PaymentSecrets__EncryptionKey from secret manager. Keep stable per environment.

Later Payment API must explicitly choose Test/Live on the server, persist payment environment and credential version/reconcile in-flight payments before key replacement, and verify provider signatures/capture. IRazorpayCredentialReader is server-only. No active-mode toggle yet to avoid accidentally accepting live payments. Do not replace configured credentials while payments are in flight in future production workflows until safe rotation/versioning is implemented.

Tests cover encryption, random nonce, context binding and key mismatch; no tests have been executed, no PostgreSQL migration or actual Razorpay connection has been verified. Admin UI and real payment gateway integration remain pending.
