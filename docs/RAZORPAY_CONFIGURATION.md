# Razorpay configuration (server only)

Separate payment_gateway_configurations table, one row per Razorpay mode (Test / Live), no secrets in general settings. The added migration takes the model to 65 business tables (66 including EF history) after the webhook migration, with the original four views. No credentials are seeded. No real gateway requests, mode activation, payment order creation, refunds are implemented here; signed webhook ingestion and event history are implemented separately.

GET /api/v1/admin/payment-gateways/razorpay lists configured modes, key IDs and secret-presence flags. PUT /api/v1/admin/payment-gateways/razorpay/Test or /Live saves the selected mode. Both require AdminOnly. Body: keyId, keySecret, webhookSecret, optional webhookAccountId. Send real credentials only to your own HTTPS API (never chat, logs or Git). Null secret preserves previous value; new or changed key ID requires new secret. Use a separate webhook secret (16+ characters), distinct across Test and Live. Previous webhook secret is retained for a 48-hour retry grace period on rotation. A second rotation during that period is rejected. Account ID is optional but recommended and enforced when configured. Null account ID preserves the existing value. Key ID prefix must match mode. Responses never contain secrets/ciphertext. Credential storage does not verify provider validity.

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

Later Payment API must explicitly choose Test/Live on the server, persist payment environment and credential version/reconcile in-flight payments before key replacement, and verify provider signatures/capture. IRazorpayCredentialReader is server-only. No active-mode toggle yet to avoid accidentally accepting live payments. Webhook URL is derived from the mode path and deployed public API hostname; it is not a user-supplied outbound fetch URL. Do not replace configured credentials while payments are in flight in future production workflows until safe rotation/versioning is implemented.

Tests cover encryption, random nonce, context binding and key mismatch; no tests have been executed, no PostgreSQL migration or actual Razorpay connection has been verified. Admin UI and real payment gateway integration remain pending.


See [webhook setup](RAZORPAY_WEBHOOKS.md) for dashboard URLs, event selection, signature validation, duplicate handling and outstanding reconciliation work.
