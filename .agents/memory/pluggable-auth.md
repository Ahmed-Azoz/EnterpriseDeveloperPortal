---
name: Pluggable Authentication System
description: Design decisions for the IAuthenticationProvider abstraction and its two implementations (Local Identity, Company stub).
---

# Pluggable Authentication System

## Rule
Controllers and services must only inject `IAuthenticationProvider` (Application layer). They must never reference `LocalIdentityProvider`, `CompanyIdentityProvider`, `UserManager`, or `SignInManager` directly.

**Why:** The active provider is swapped at runtime via `Authentication:Provider` in appsettings.json. Concrete references would break the provider-switching contract.

**How to apply:** Any new controller or service that needs to log users in/out must take `IAuthenticationProvider` as a constructor parameter.

---

## Key design choices

### AddIdentityCore, not AddIdentity
`AddIdentityCore<IdentityUser>()` is used in `Infrastructure/DependencyInjection.cs` instead of `AddIdentity`.
`AddIdentity` internally calls `AddAuthentication` and registers its own cookie schemes, which would conflict with the `AddAuthentication` + `AddCookie` already configured in `Web/Program.cs`.
`AddIdentityCore` provides only `UserManager` and `RoleManager` without touching the auth pipeline.

### Cookie issuance is always the controller's responsibility
`LocalIdentityProvider.LoginAsync` returns a `ClaimsPrincipal`; it never calls `SignInAsync`.
The controller calls `HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, result.Principal)`.
This keeps HTTP concerns out of the provider and makes providers unit-testable without an HttpContext.

### Separate AuthenticationDbContext
Identity tables are in `AuthenticationDbContext : IdentityDbContext<IdentityUser>`, separate from `ApplicationDbContext`.
Migrations for each context are tracked independently (`Migrations/` vs `Migrations/Identity/`).
Both contexts share the same connection string (`DefaultConnection`).

### IdentitySeeder
Called between `builder.Build()` and `app.Run()` in `Program.cs`.
Catches all exceptions and logs a Warning — the app continues even without a database.
Seeds: role `Admin`, user `admin` / `Admin@123` (password hardcoded — see task #31 to move to config).

### AuthResult DTO
Located in `Application/Common/Interfaces/AuthResult.cs`.
Uses `System.Security.Claims.ClaimsPrincipal` (BCL, not ASP.NET Core specific) — safe in the Application layer.
Factory methods: `AuthResult.Success(principal)` and `AuthResult.Failure(errorMessage)`.

### Provider selection
`DependencyInjection.cs` reads `configuration["Authentication:Provider"]`.
Unknown values fall back to `LocalIdentityProvider` (no crash).
Both `"Local"` (case-insensitive) and the fallback map to `LocalIdentityProvider`.
Only `"Company"` (case-insensitive) maps to `CompanyIdentityProvider`.
