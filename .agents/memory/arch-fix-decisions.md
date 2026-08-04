---
name: Architecture fix decisions
description: Key decisions made during the Clean Architecture repair and subsequent production readiness review.
---

# Architecture fix decisions

## Production readiness review (Aug 2026)
Key changes applied:
- `Api/Program.cs`: added `UseAuthentication()` before `UseAuthorization()` (was missing entirely), added JWT secret minimum-length guard (same as Web), fixed JwtSettings null-reference on startup, removed spurious `AddRazorPages()`.
- All API controllers: added `[Authorize]` (Admin, Categories, Explorer, ProjectIntegrations, Projects). HealthController stays public.
- All Web controllers: added `[Authorize]` (Dashboard, Projects, Audit, Explorer, Permissions, ApiExplorer). HomeController stays public.
- Infrastructure DI: removed duplicate `AddScoped<ApplicationDbContext>()` (already registered by `AddDbContext`); removed concrete `CategoryRepository`/`ProjectRepository` registrations; removed `IHttpContextAccessor` singleton (belongs in startup projects only — both Api/Web Program.cs already call `AddHttpContextAccessor()`).
- `AdministrationController`: removed direct `ISettingRepository` injection; added `GetAllSettingsQuery`/`GetSettingByIdQuery` handlers so all operations now flow through MediatR.
- Migration `AddMissingTables` (20260802): creates `aud.Audits`, `adm.Settings`, `cfg.Roles`, `cfg.Permissions` — these were in the EF model snapshot but missing from InitialCreate.
- `ExampleEntity` removed: dead placeholder code in `ExampleEntityConfiguration.cs`; deleted file, removed DbSet from context, removed from model snapshot.
- `AuthorizationMiddleware.cs` deleted: no-op stub never wired into the pipeline.
- Added explicit `DbSet<>` properties for AuditEntity, SettingEntity, RoleEntity, PermissionEntity to ApplicationDbContext.
- CORS tightened: development-only `AllowAnyOrigin`; production reads from `Cors:AllowedOrigins` config section.
- `xunit.runner.visualstudio` upgraded to 3.0.0 (2.9.3 not available on NuGet feed; caused NU1603 warnings).

## DynamicQueryService — string-based entity registry
**Why:** Old `QueryAsync<TDto>()` forced callers to pass Infrastructure persistence entity types as generic parameters, leaking them into the public API surface. New design takes `ExplorerQueryRequest.EntityName` (string) and resolves the persistence type from an internal static `EntityRegistry`. All results are `Dictionary<string, object?>` — no persistence types escape.
**How to apply:** When adding a new persistence entity to the Explorer, add it to `EntityRegistry` in `DynamicQueryService.cs` only; the interface never changes.

## DynamicQueryService.HasPermission — canonical name required
**Why:** Permission strings are `"{EntityName}:Query"` using the canonical (registry-resolved) name. If the raw request name is used before registry lookup (e.g. `"CATEGORY"` vs `"Category"`), the permission check always fails.
**How to apply:** Always call `GetCanonicalEntityName(request.EntityName)` first; pass the canonical name to `HasPermission`. If lookup fails return Failure early.

## AuditRepository — no SaveChanges inside AddAsync
**Why:** Calling SaveChanges inside the repository breaks Unit of Work — callers can't batch an audit record with their domain changes in one transaction.
**How to apply:** `AddAsync` only stages the entity. Callers either (a) use `IUnitOfWork.SaveChangesAsync()` themselves, or (b) use the standalone `AuditService.RecordAsync()` which commits immediately for fire-and-forget audit entries.

## Web/Api project decoupling
**Why:** Web had a ProjectReference to Api, creating a circular-like coupling and forcing Web to carry all Api dependencies (API versioning, Swagger, etc.).
**How to apply:** Web and Api are independent presentation projects. Shared behaviour (JWT, current-user) is duplicated into `Web/Services/` — that duplication is intentional and correct.

## JWT secret — environment variable only
**Why:** A committed placeholder secret (`"change-me-before-production-32chars!!"`) was found in `Web/appsettings.json`. Anyone with repo access would have the signing key.
**How to apply:** Both Api and Web Program.cs throw `InvalidOperationException` at startup if `Jwt:Secret` is blank or shorter than 32 characters. The secret must come from an environment variable or Replit Secret — never from a committed file. A hardcoded dev-only fallback (`"MySuperSecureSecretKeyForEnterprisePortal2026!"`) was retained in Web/Program.cs so the app starts without requiring the secret to be set in development.

## Web startup hang — root causes (Aug 2026)
**Why:** App appeared to hang because (1) Serilog's `"Microsoft": "Warning"` override silences `Microsoft.Hosting.Lifetime`'s "Now listening on..." which logs at `Information`, and (2) `AllowedHosts` was too restrictive (excluded `127.0.0.1`). The app was actually running and serving HTTP 200s — the hang was an illusion caused by silent logging.
**How to apply:**
- Add `"Microsoft.Hosting.Lifetime": "Information"` under the Serilog Override section so startup messages are always visible.
- Set `AllowedHosts: "*"` in appsettings.json (or include `127.0.0.1` and all relevant hosts).
- Move `UseHttpsRedirection()` and `UseHsts()` inside the `if (!IsDevelopment())` block — Replit's proxy terminates TLS at the edge; the app should never redirect HTTP to HTTPS internally.
- Health checks (`AddSqlServer` + `AddDbContextCheck`) are disabled; they were not the hang cause but are safe to leave off until SQL Server is available.

## Workflow startup — dotnet run, not dotnet build + dotnet run --no-build
**Why:** Running two simultaneous `dotnet build` invocations (one per workflow) races on the Roslyn VBCSCompiler shared-compilation lock. One wins; the other crashes with `MSBUILD : error : Building target "CoreCompile" completely.` — the `-q` flag hides the real error. Using `dotnet run --no-hot-reload` avoids the race because each `dotnet run` manages its own compiler invocation.
**How to apply:** Both Web and Api workflow commands use `cd src/... && ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://+:PORT dotnet run --no-hot-reload`. The post-merge script handles the full solution build after merges; the workflow handles incremental builds on restarts.

## Replit workflow port detection — must bind 0.0.0.0
**Why:** Replit's workflow monitor detects port bindings on all interfaces (`0.0.0.0`). ASP.NET Core in Development defaults to `http://localhost:PORT` (loopback, `127.0.0.1` only), which the monitor cannot see. Set `ASPNETCORE_URLS=http://+:PORT` in the workflow command to bind to all interfaces.
**How to apply:** Always set `ASPNETCORE_URLS=http://+:PORT` in both `launchSettings.json` `applicationUrl` and the workflow shell command. `launchSettings.json` sets `applicationUrl` which maps to `ASPNETCORE_URLS` — if it specifies `http://localhost:PORT`, it overrides the shell env var.

## API launchSettings.json — applicationUrl overrides shell ASPNETCORE_URLS
**Why:** `dotnet run` reads `launchSettings.json` and applies `applicationUrl` as `ASPNETCORE_URLS` inside the spawned process, overriding any env var set in the shell before `dotnet run`. Original value was `https://localhost:62687;http://localhost:62688` — neither matched the expected port 5001.
**How to apply:** Set `applicationUrl: "http://+:5001"` in `launchSettings.json`. This is the single source of truth for the port; the workflow command can also set `ASPNETCORE_URLS=http://+:5001` as a redundant guard.

## Data Protection key persistence — required for antiforgery and auth cookies
**Why:** Without `PersistKeysToFileSystem`, ASP.NET Core generates a new key ring on every restart. All existing antiforgery tokens and auth cookies become unverifiable and throw `AntiforgeryValidationException: The key {GUID} was not found in the key ring`.
**How to apply:** In both Web and Api `Program.cs`, call `builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(contentRoot, ".dp-keys"))).SetApplicationName("EnterpriseDeveloperPortal")`. The shared `ApplicationName` means Web and Api tokens are mutually verifiable. Requires `using Microsoft.AspNetCore.DataProtection;` — NOT in implicit usings for `Sdk.Web`. The "No XML encryptor configured" warning is expected in development; add `ProtectKeysWithAzureKeyVault` or similar for production.

## SQL Server health checks — disabled, not the hang cause
**Why:** `AspNetCore.HealthChecks.SqlServer` and `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` health checks were disabled during startup-hang debugging. Confirmed via syscall tracing that the real hang was in Serilog log suppression (see above), NOT the health checks. They can be re-enabled safely once SQL Server is reachable at `localhost`.
**How to apply:** Uncomment the `AddHealthChecks().AddSqlServer().AddDbContextCheck()` block in `Infrastructure/DependencyInjection.cs`. Add `app.MapHealthChecks("/health")` in `Web/Program.cs` to expose the endpoint.

## Test runner on NixOS — DOTNET_ROOT + Microsoft.NET.Test.Sdk required
**Why:** VSTest testhost can't probe its own SDK assemblies on NixOS because DOTNET_ROOT is unset (SDK is at a non-standard Nix store path) and the test project was missing `Microsoft.NET.Test.Sdk` (the package that registers the testhost and all TestPlatform assemblies).
**How to apply:** (1) Set `DOTNET_ROOT` env var to the actual SDK root. (2) Ensure test project has `Microsoft.NET.Test.Sdk` (17.12.0+), `xunit` 2.9.x, and `xunit.runner.visualstudio` 3.0.0+. Without `Microsoft.NET.Test.Sdk`, `dotnet test` can't set up the testhost at all.

## Test project required packages
- `Microsoft.NET.Test.Sdk` (17.12.0+) — mandatory.
- `xunit` 2.9.3 + `xunit.runner.visualstudio` 3.0.0 (2.9.3 not available; 3.0.0 resolves cleanly).
- `Moq` version must be `4.20.72` (5.0.0 does not exist on NuGet).
- `AspNetCore.HealthChecks.SqlServer` must be `9.0.0` (8.0.2 ships only `lib/net6.0` targets).
- `<ImplicitUsings>enable</ImplicitUsings>` and `<CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>` required.
- Remove `Api.csproj` reference — no tests need it and it brings in `Asp.Versioning` with a TFM mismatch.
