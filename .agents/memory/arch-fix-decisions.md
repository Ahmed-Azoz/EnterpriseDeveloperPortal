---
name: Architecture fix decisions
description: Key decisions made during the Clean Architecture repair (removing Api→Web coupling, fixing DynamicQueryService, AuditRepository UoW, Web controller bypass).
---

# Architecture fix decisions

## DynamicQueryService — string-based entity registry
**Why:** Old `QueryAsync<TDto>()` forced callers to pass Infrastructure persistence entity types as generic parameters, leaking them into the public API surface. New design takes `ExplorerQueryRequest.EntityName` (string) and resolves the persistence type from an internal static `EntityRegistry`. All results are `Dictionary<string, object?>` — no persistence types escape.
**How to apply:** When adding a new persistence entity to the Explorer, add it to `EntityRegistry` in `DynamicQueryService.cs` only; the interface never changes.

## Web project — no Api reference
**Why:** `Web.csproj` had a direct `<ProjectReference>` to `Api.csproj`, creating an illegal coupling between two deployable presentation layer apps.
**How to apply:** `JwtSettings`, `JwtService`, and `CurrentUserService` are duplicated in `Web/Services/`. They are intentional copies, not shared code. Do not re-introduce the Api reference.

## AuditRepository.AddAsync — no SaveChangesAsync
**Why:** Calling `_context.SaveChangesAsync()` inside `AddAsync()` broke the Unit of Work: callers that wanted to combine the audit write with other writes in a single transaction got silent partial commits.
**How to apply:** All `AddAsync` / `UpdateAsync` / `RemoveAsync` on repositories must NOT call `SaveChangesAsync`. Callers are responsible for committing via `IUnitOfWork.SaveChangesAsync()`.

## Web controllers — IMediator, not repos/services directly
**Why:** Web controllers were injecting Application/Infrastructure interfaces (`IProjectRepository`, `IAuditRepository`, etc.) and calling them directly, bypassing MediatR and all pipeline behaviours (validation, logging, auditing).
**How to apply:** Web controllers inject only `IMediator` (and `IDynamicQueryService` where needed). All data access goes through CQRS handlers.

## AuditController.Details / PermissionsController.Roles — DTO→Domain mapping at controller
**Why:** Existing Razor partial views (`_AuditDetails.cshtml`, `_RoleEdit.cshtml`) are bound to `@model AuditRecord` / `@model Role` (domain entities). MediatR handlers return DTOs. Rather than change the views, controllers map DTOs back to domain entities before passing to `PartialView()`. Web still references the Domain project so this is valid.
**How to apply:** Keep the mapping at the controller boundary; it's the adapter between Application DTOs and existing view models.

## NumberOfApis in DashboardController set to 0
**Why:** `_projectRepo.GetProjectIntegrationsAsync()` (with no project ID) does not exist on `IProjectRepository`. The nearest replacement (`GetProjectIntegrationsQuery`) requires a specific `ProjectId`. Adding a cross-project aggregation query would be a new feature outside the scope of this fix.
**How to apply:** When a "total integration count" feature is needed, add a `GetAllProjectIntegrationsQuery` handler in Application and wire it here.

## DynamicQueryService — canonical name before permission check
**Why:** `EntityRegistry` is case-insensitive so `"CATEGORY"` resolves to `typeof(Category)`. But `HasPermission("Query", "CATEGORY")` builds `"CATEGORY:Query"` which doesn't match the stored permission `"Category:Query"`. The fix: do the registry lookup first, then call `GetCanonicalEntityName()` to get the properly-cased key, and use that in `HasPermission`.
**How to apply:** In all three public methods (`QueryAsync`, `ExecuteUpdateAsync`, `ExecuteDeleteAsync`), entity lookup comes before permission check and uses the canonical name.

## Test runner on NixOS — DOTNET_ROOT + Microsoft.NET.Test.Sdk required
**Why:** VSTest testhost can't probe its own SDK assemblies on NixOS because DOTNET_ROOT is unset (SDK is at a non-standard Nix store path) and the test project was missing `Microsoft.NET.Test.Sdk` (the package that registers the testhost and all TestPlatform assemblies).
**How to apply:** (1) Set `DOTNET_ROOT` env var to the actual SDK root (`dirname $(realpath $(which dotnet))`). (2) Ensure test project has `Microsoft.NET.Test.Sdk` (17.12.0+), `xunit` 2.9.x, and `xunit.runner.visualstudio` 2.9.x. Without `Microsoft.NET.Test.Sdk`, `dotnet test` can't set up the testhost at all.

## Test project required packages
- `Microsoft.NET.Test.Sdk` (17.12.0+) — mandatory, not optional.
- `xunit` 2.9.3 + `xunit.runner.visualstudio` 2.9.3 — matched versions for TestPlatform 17.x.
- `Moq` version must be `4.20.72` (5.0.0 does not exist on NuGet).
- `AspNetCore.HealthChecks.SqlServer` must be `9.0.0` (8.0.2 ships only `lib/net6.0` targets; the partial NuGet cache entry causes testhost probe failures).
- `<ImplicitUsings>enable</ImplicitUsings>` and `<CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>` required.
- Remove `Api.csproj` reference — no tests need it and it brings in `Asp.Versioning` with a TFM mismatch.
