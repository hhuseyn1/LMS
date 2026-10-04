# Security notes

Deployment requirements that code alone cannot enforce.

## Secrets
- No secrets are tracked. Keep them in the untracked `.env.<APP_ENV>` files (use `.env` as the list of variable names), or in user-secrets / Key Vault.
- `AuthenticationSettings:SigningKey` must be at least 32 characters. The API refuses to start with a shorter key or with
  the key that was once committed to this repository (it remains in git history).
- **Rotate every environment that ever used the old development signing key, database password or Redis password.**
  Rewriting git history (for example `git filter-repo`) is a separate decision for the repository owner.

## Environments
- The API image defaults to `Production`. Local development sets `ASPNETCORE_ENVIRONMENT=Development` and
  `ApiSettings__SeedDemoData=true` in `.env.Local`; demo accounts are only seeded when both are set.
- Outside Development, `BlobStorageSettings:ConnectionString` is required (private files are never served from the web root).

## Reverse proxies
- `X-Forwarded-*` headers are only trusted from `ApiSettings:KnownProxies` / `ApiSettings:KnownNetworks`
  (for example `ApiSettings__KnownNetworks__0=169.254.0.0/16` on Azure App Service). Without them the API sees the proxy's
  address, which weakens per-IP rate limiting.

## Front end
- A Content-Security-Policy is injected into `index.html` at build time. When the SPA is served from S3/CloudFront,
  add a CloudFront response-headers policy with `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy`
  and `Strict-Transport-Security` (nginx adds the first four for the container).

## Data
- Files uploaded to private folders live in `App_Data/private` (mounted as a volume in `compose.yaml`).
