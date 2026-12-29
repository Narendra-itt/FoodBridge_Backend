# FoodBridge Production Deployment Guide

## 1. Required Environment Variables & Secrets

Never store production secrets in `appsettings.json` or source control. Supply them via your cloud secrets manager or environment variables:

- `ConnectionStrings__DefaultConnection` — SQL Server connection string
- `Jwt__Issuer` — e.g. `FoodBridge`
- `Jwt__Audience` — e.g. `FoodBridge.Clients`
- `Jwt__SecretKey` — minimum 32-character cryptographically random secret
- `Cors__AllowedOrigins__0` — production frontend origin (e.g. `https://app.foodbridge.org`)
- `Storage__UploadsPath` — persistent volume path outside application source directory
- `ImpactEstimation__MealsPerUnit` / `ImpactEstimation__Co2KgPerUnit` — configurable conversion factors

## 2. Database Migrations (Non-Destructive)

Generate an idempotent SQL script for review before applying to production:

```powershell
dotnet ef migrations script --idempotent --project src/FoodBridge.Infrastructure --startup-project src/FoodBridge.API --output release-migrations.sql
```

## 3. Docker Compose (Local Full-Stack)

```powershell
$env:MSSQL_SA_PASSWORD="YourStrong!Password123"
$env:JWT_SECRET_KEY="Your_32_Plus_Char_Cryptographic_Secret_Key_Here!"
docker compose up --build
```

## 4. Health & Observability

- Health check endpoint: `GET /health` (verifies application & SQL Server connectivity).
- Every HTTP response includes `X-Correlation-ID` for distributed log correlation.
- Security headers (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`) and `/api/auth/*` rate limiting are enabled by default.
