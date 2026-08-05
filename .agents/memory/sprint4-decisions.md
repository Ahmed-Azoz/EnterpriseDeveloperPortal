---
name: Sprint 4 production-readiness decisions
description: Key design decisions from the Sprint 4 (caching, background jobs, health, reporting, notifications, saved ops) implementation.
---

## Swagger cache
- `SwaggerReader` now accepts `IMemoryCache`, `IOptions<PortalSettings>`, and `ILogger` in its constructor. Tests must supply all four args.
- Cache key: `"swagger:{url}"`. TTL from `Portal:SwaggerCache:TtlMinutes` (default 10 min).
- `_knownKeys` is a static `ConcurrentBag<string>` — allows `InvalidateAll()` across scoped instances.
- `ISwaggerReader` now has `InvalidateCache(url)` and `InvalidateAll()`. Any mock or stub of `ISwaggerReader` must implement these.

## Hosted background services
- All 5 hosted services extend `PeriodicHostedServiceBase` which extends `BackgroundService`.
- They are singletons (DI default for hosted services); all scoped deps resolved via `IServiceScopeFactory`.
- Initial delay: 15 s to let the host finish startup before first run.
- Registered in `Program.cs` via `AddHostedService<T>()` after `AddInfrastructure`.
- `IProjectRepository.GetAllDomainAsync()` is the correct method — not `GetAllAsync()`.

## Monitoring singletons
- `IConnectionHealthService` and `IApiHealthService` are singletons registered in `DependencyInjection.cs`.
- They hold state in `ConcurrentDictionary` — no DB persistence, resets on app restart.
- Status thresholds: Warning ≥ 2 failures, Offline ≥ 5 failures (from `HealthCheckSettings`).

## Notifications
- `INotificationService` is singleton with a 100-item ring buffer (`ConcurrentQueue`).
- Notifications are never persisted — ring buffer resets on app restart.
- Topbar bell uses `fetch('/api/notifications/count')` polling every 30 s for the badge.

## Saved operations
- `SavedOperationRecord` does NOT extend `BaseEntity<Guid>` — it has its own `IsDeleted` field.
- Soft-delete filter is applied in `SavedOperationConfiguration.HasQueryFilter`, not via `ApplySoftDeleteFilter<T>`.
- EF migration name: `SavedOperations`.

## Reports
- `ReportService` generates CSV (no packages) and Excel (XML Spreadsheet 2003 format — no ClosedXML needed).
- `ReportController` is separate from `AdministrationController`.
- Report view is at `/Report`.

## Portal settings
- `PortalSettings` bound from section `"Portal"` in appsettings.json.
- Registered in `DependencyInjection.cs` via `services.Configure<PortalSettings>(config.GetSection("Portal"))`.

## Dashboard (real data)
- `DashboardController` now injects: `ApplicationDbContext`, `IAuditRepository`, `IConnectionHealthService`, `IApiHealthService`, `UserManager<IdentityUser>`.
- User count wrapped in try/catch since `UserManager` depends on Identity DB availability.
- CPU% is 0 (async sampling would require a background job or OS call; deferred).

## ApiExplorerController
- Only the `RefreshSwaggerCache` endpoint was added — the rest of the original Sprint 3 controller is unchanged.
- Adding endpoints inside the class, not at the end of the file (which is after the closing brace).

**Why:** Adding code after the class's closing `}` produces CS1519/CS1513 syntax errors. Always verify the insertion point is inside the class body.
