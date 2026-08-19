# EnterpriseDeveloperPortal

Production-ready Enterprise Developer Portal built with ASP.NET Core 9, Clean Architecture, CQRS, Entity Framework Core, SQL Server and ASP.NET Core Identity.

## Projects
- `EnterpriseDeveloperPortal.Web` — MVC web front-end (this repo's primary project)
- `EnterpriseDeveloperPortal.Api` — REST API (Swagger, versioning, health checks, Serilog)
- `EnterpriseDeveloperPortal.Application` — Use cases (MediatR, FluentValidation, pipeline behaviors)
- `EnterpriseDeveloperPortal.Domain` — Domain entities and domain events
- `EnterpriseDeveloperPortal.Infrastructure` — EF Core, SQL Server, repositories, background jobs
- `EnterpriseDeveloperPortal.SharedKernel` — Base entity, Result pattern, common exceptions/interfaces

## Architecture

The solution follows **Clean Architecture** with CQRS.

```
Presentation (Web / API)
            │
            ▼
Application (MediatR, Validation, DTOs)
            │
            ▼
Domain (Entities, Rules, Events)
            │
            ▼
Infrastructure (EF Core, SQL Server, Identity, Background Jobs)
```
## Features

- ASP.NET Core Identity Authentication
- Enterprise Authorization Engine
- Project & Environment Management
- Dynamic Database Connections
- SQL Explorer
- API Explorer
- Swagger Discovery & Cache
- Automatic Resource Discovery
- Background Services
- Health Monitoring
- Audit Logging
- Notifications
- Reporting
- Saved Operations
- Dashboard
- Secure Credential Encryption
- 
### Main Components

- Authentication
- Authorization Engine
- Project Management
- Environment Management
- SQL Explorer
- API Explorer
- Resource Discovery
- Background Jobs
- Reporting
- Notifications
- Audit Logging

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

## Database

This solution uses **two EF Core DbContexts**.

### Authentication

```bash
Update-Database -Context AuthenticationDbContext
```

### Application

```bash
Update-Database -Context ApplicationDbContext
```

## Authorization

- All controllers require authentication (`[Authorize]`).
- Administration, background jobs, cache management, and system settings require the `Admin` role (`[Authorize(Policy = "AdminOnly")]`).
- Tokens are issued by `JwtService.CreateToken(userId, permissions)`. Pass `"Admin"` in the permissions list to grant the admin role.

## Security Notes

- CSRF protection uses the double-submit antiforgery pattern (`X-XSRF-TOKEN` header).
- Sensitive configuration values (passwords, secrets, keys) are masked in the App Config viewer.
- Exception messages are never returned to the client; errors are logged server-side.

## License

This project is private.

All Rights Reserved.

Unauthorized copying, modification, distribution, or commercial use is prohibited without the owner's written permission.