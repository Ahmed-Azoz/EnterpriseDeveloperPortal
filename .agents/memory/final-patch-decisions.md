---
name: Final Patch Decisions
description: Key architectural decisions made during the Final Patch (authorization enforcement, DB persistence, logout fix, saved ops UI).
---

## Authorization — every execution path through IAuthorizationEngine

- **ApiExplorerController.Execute** (Web, legacy manual-URL flow): was bypassing auth. Fixed by injecting `_authEngine` (already in constructor) and calling `EvaluateAsync` with `Operation="GET"`, `ResourceType="Api"`, `ResourceName=request.Path` before `ExecuteApiCommand`.
- **Api project ExplorerController** (Query/Update/Delete): was using `IDynamicQueryService`'s own permission system. Fixed by injecting `IAuthorizationEngine` and calling `AuthorizeEntityAsync` (private helper, `ResourceType="Table"`, `ResourceName=EntityName`) before each DynamicQueryService call. Ambiguous reference between `Application.Authorization.AuthorizationResult` and `Microsoft.AspNetCore.Authorization.AuthorizationResult` resolved by qualifying the return type.
- SQL Explorer (Web ExplorerController): SELECT/UPDATE/DELETE were already going through `IAuthorizationEngine`. No change needed.

**Why:** Spec requires zero alternative execution paths. The legacy Execute endpoint was created before the env-driven flow and was never wired up to the engine.

## Connection Health History — DB persistence

- New schema: `mon.ConnectionHealthHistory`
- Entity: `ConnectionHealthHistoryRecord` (Infrastructure Persistence Entities)
- Domain model/interface: `ConnectionHealthHistoryEntry` + `IConnectionHealthHistoryRepository` (Application/Monitoring, same file)
- ConnectionHealthHostedService now resolves `IConnectionHealthHistoryRepository` from the scope and writes a batch of entries after each probe cycle. Calls `_health.Get(env.Id)` to snapshot the current in-memory status for FailureCount/Status.
- Registered as scoped in `DependencyInjection.cs`.

## Notifications — DB persistence

- Persistence entity: `StoredNotification` → `ntf.Notifications` table (named to avoid clash with Application-layer `NotificationRecord` POCO).
- `DbNotificationService` implements `INotificationService` as a singleton using `IServiceScopeFactory` for all DB access (EF DbContext is scoped, not thread-safe in singleton).
- `RunSync<T>` helper: acceptable because `INotificationService` interface has synchronous members that cannot be changed without breaking all callers (controllers, hosted-service base).
- Replaces `InMemoryNotificationService` in DI. API endpoints and UI polling unchanged.

**Why:** Ring-buffer was lost on every app restart. Spec requires persistence.

## Saved Operations UI

- New `SavedOperationsPageController` (route `/saved-operations`) serves a Razor view.
- View (`Views/SavedOperations/Index.cshtml`) is pure client-side JS calling existing `/api/saved-operations` endpoints.
- Tab switching: All / Favorites (`/api/saved-operations/favorites`) / Recent (`/api/saved-operations/recent?count=20`).
- Search and type-filter applied client-side after fetch.
- Sidebar link added at `_Sidebar.cshtml`.

## Logout

- **Bug fixed:** `_Topbar.cshtml` had `<a href="/Account/Logout">` (GET) but `AccountController.Logout` requires `[HttpPost]` + `[ValidateAntiForgeryToken]`. Replaced with a `<form method="post">` + `@Html.AntiForgeryToken()` + `<button type="submit">`.
- The `AccountController.Logout` implementation itself was already correct: `_authProvider.SignOutAsync()` → `HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme)` → `RedirectToAction(nameof(Login))`.
- Added `Cache-Control: no-store, no-cache, must-revalidate` + `Pragma: no-cache` via `Response.OnStarting` middleware in `Program.cs` (fires after auth so `User.Identity` is populated). Prevents browser Back from restoring authenticated pages.

## EF Migration

- `PersistHealthHistoryAndNotifications` — adds `mon.ConnectionHealthHistory` and `ntf.Notifications` tables.
