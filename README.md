# EnterpriseDeveloperPortal

Production-ready ASP.NET Core 9 Modular Monolith / Clean Architecture solution skeleton.

## Projects
- EnterpriseDeveloperPortal.Api - Presentation layer (Controllers, Swagger, API Versioning, Health Checks, Serilog)
- EnterpriseDeveloperPortal.Application - Use cases (MediatR, FluentValidation, pipeline behaviors)
- EnterpriseDeveloperPortal.Domain - Domain entities, domain events, repository interfaces
- EnterpriseDeveloperPortal.Infrastructure - EF Core, SQL Server, DbContext, Health Checks
- EnterpriseDeveloperPortal.SharedKernel - Base entity, Result pattern, common exceptions/interfaces

## Run
```
cd src/EnterpriseDeveloperPortal.Api
dotnet ef database update
dotnet run
```

## Endpoints
- Swagger UI: /swagger
- Health: /health, /health/live
- Sample versioned endpoint: /api/v1/health
