# EnterpriseDeveloperPortal

Production-ready ASP.NET Core 9 Modular Monolith / Clean Architecture solution.

## Projects
- `EnterpriseDeveloperPortal.Web` — MVC web front-end (this repo's primary project)
- `EnterpriseDeveloperPortal.Api` — REST API (Swagger, versioning, health checks, Serilog)
- `EnterpriseDeveloperPortal.Application` — Use cases (MediatR, FluentValidation, pipeline behaviors)
- `EnterpriseDeveloperPortal.Domain` — Domain entities and domain events
- `EnterpriseDeveloperPortal.Infrastructure` — EF Core, SQL Server, repositories, background jobs
- `EnterpriseDeveloperPortal.SharedKernel` — Base entity, Result pattern, common exceptions/interfaces

## Required Environment Variables / Secrets

> **Never commit credentials to source control.** Supply the values below as environment
> variables (or Replit Secrets). Use `appsettings.Development.json.example` as a template.

| Variable | Description |
|---|---|
| `ConnectionStrings__DefaultConnection` | Full SQL Server connection string, e.g. `Server=localhost;Database=EnterpriseDeveloperPortalDb;TrustServerCertificate=True;UserId=sa;Password=<your-password>` |
| `Jwt__Secret` | JWT signing secret — **minimum 32 characters**. Never use a default value in production. |

The Web project will refuse to start if `Jwt__Secret` is missing or fewer than 32 characters.

## Running Locally

```bash
# 1. Set required secrets (PowerShell example)
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=EnterpriseDeveloperPortalDb;TrustServerCertificate=True;UserId=sa;Password=YOUR_PASSWORD"
$env:Jwt__Secret = "your-minimum-32-character-signing-secret"

# 2. Apply migrations (run once)
cd src/EnterpriseDeveloperPortal.Infrastructure
dotnet ef database update --startup-project ../EnterpriseDeveloperPortal.Web

# 3. Start the web project
cd src/EnterpriseDeveloperPortal.Web
dotnet run
```

## Endpoints (Web)
- Portal: `https://localhost:5001`
- Administration: `https://localhost:5001/Administration` *(requires Admin role)*

## Endpoints (API)
- Swagger UI: `/swagger`
- Health: `/health`, `/health/live`
- Sample versioned endpoint: `/api/v1/health`

## Authorization

- All controllers require authentication (`[Authorize]`).
- Administration, background jobs, cache management, and system settings require the `Admin` role (`[Authorize(Policy = "AdminOnly")]`).
- Tokens are issued by `JwtService.CreateToken(userId, permissions)`. Pass `"Admin"` in the permissions list to grant the admin role.

## Security Notes

- CSRF protection uses the double-submit antiforgery pattern (`X-XSRF-TOKEN` header).
- Sensitive configuration values (passwords, secrets, keys) are masked in the App Config viewer.
- Exception messages are never returned to the client; errors are logged server-side.
