---
name: Resource Discovery Sprint 3
description: IResourceDiscoveryService design, ResourceRecord schema extension, IApiExecutionService dual-overload pattern, token acquisition, environment-driven API Explorer additions.
---

## ResourceRecord Schema Extension
Four new columns added via `EnterpriseResourceDiscovery` migration:
- `Source` (nvarchar 50) — "Database" or "API"
- `IsActive` (bit, default 1) — sync status; separate concept from EF soft-delete `IsDeleted`
- `LastSyncedAt` (datetime2, nullable)
- `Metadata` (nvarchar(max)) — JSON for API resources (Method, Path, OperationId, Summary, Version, Parameters)

**Why:** `IsDeleted` = admin-deleted; `IsActive` = disappeared from last sync. Both coexist.

## IResourceDiscoveryService
Placed in `Application.ResourceDiscovery.Interfaces`. Four methods:
- `SyncDatabaseResourcesAsync(environmentId)` — uses IDatabaseConnectionFactory + ISchemaReader (GetTablesAsync + GetViewsAsync)
- `SyncApiResourcesAsync(environmentId)` — uses ISwaggerReader on env's configured SwaggerUrl
- `SyncEnvironmentAsync(environmentId)` — both of the above
- `SyncProjectAsync(projectId)` — iterates all IsActive environments

Implementation in `Infrastructure.ResourceDiscovery.ResourceDiscoveryService` uses `ApplicationDbContext` directly (same pattern as AuthorizationEngine).

**Upsert key:** (ProjectId, EnvironmentId, ResourceType, ResourceName) — matches the unique index.
**Mark-inactive:** after upsert loop, any previously-active record not in the discovered set gets `IsActive = false` (never hard-deleted).

## ISchemaReader Extension
Added `GetViewsAsync(DbConnection, CancellationToken)` — queries `INFORMATION_SCHEMA.VIEWS`, returns `TableInfo[]`. Same `FullName` = `[schema].[name]` pattern as `GetTablesAsync`.

## IApiExecutionService Dual Overloads
Two overloads to avoid breaking `ExecuteApiCommandHandler`:
1. `ExecuteGetAsync(swagger, op, params, ct) → Result<string>` — legacy, delegates to overload 2
2. `ExecuteGetAsync(swagger, op, params, ProjectApiConfiguration?, ct) → Result<ApiExecutionResult>` — rich result with StatusCode, ResponseSizeBytes, Duration, IsSuccess

**Why:** returning `ApiExecutionResult` was needed for audit; but changing the existing return type would break the MediatR command handler. Adding an overload with a different signature preserves the handler.

## Token Acquisition
`ApiExecutionService` handles three `AuthenticationType` values:
- `"ClientCredentials"` → POST to `TokenApiUrl` with `grant_type=client_credentials`, parse `access_token`/`expires_in`, cache by `"ext-token:{environmentId}"` with TTL = `expires_in - 60s`
- `"Bearer"` → decrypt `EncryptedClientSecret` via `IEncryptionService`, inject as Bearer
- `"None"` (default) → no auth header

**Why:** Existing `ApiExecutionService` had a naive `IsTokenProvider` URL check. This replaces it with real OAuth2 client credentials flow without touching the MediatR handler path.

## Environment-Driven API Explorer
`ApiExplorerController` extended (not rewritten) with three new actions:
- `GetApiEnvironments(projectId)` — returns envs where `ApiExplorerEnabled=true` and `SwaggerUrl` non-null
- `GetEnvironmentSwagger(environmentId)` — reads swagger from env's configured URL
- `ExecuteFromEnvironment(ApiEnvironmentExecuteRequest)` — full flow: feature flag → IAuthorizationEngine → ISwaggerReader → IApiExecutionService (rich overload) → AuditService

Legacy `GetControllers`, `GetOperations`, and `Execute` actions are unchanged.

## Admin Resources Page
`AdministrationController.Resources()` + `GetResourcesData()` + `SyncProject()` + `SyncEnvironment()`.
`AdministrationController` constructor gained three new injected services: `IResourceDiscoveryService`, `IProjectEnvironmentRepository`, `ApplicationDbContext`.
`GetResourcesData` uses `IgnoreQueryFilters()` so admins see inactive resources.
`Resources.cshtml` uses fetch+JS to load, filter, and display; no page reload for sync.

## How to Apply in Next Work
- Any feature needing resource lookup should query `cfg.Resources` filtered by `IsActive = true` and scope by `EnvironmentId`.
- Run `SyncEnvironmentAsync` before showing resources to users when freshness matters.
- `IApiExecutionService.ExecuteGetAsync(..., ProjectApiConfiguration?, ct)` is the canonical execute path for environment-driven calls.
- Use `"ext-token:{environmentId}"` as the cache key pattern to check/invalidate cached tokens.
