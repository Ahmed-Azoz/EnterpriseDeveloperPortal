# EnterpriseDeveloperPortal.E2E — Real Browser (Playwright/Chromium) End-to-End Tests

This project drives the **actual, running** `EnterpriseDeveloperPortal.Web` application with a
real Chromium browser via [Microsoft.Playwright](https://playwright.dev/dotnet/). It does **not**
mock HTTP requests, use `WebApplicationFactory`/in-memory `TestServer`, or bypass authorization —
every interaction goes through the real login page, real cookies, and the real UI.

## What it covers

`PermissionsFlowE2ETests.FullPermissionsLifecycle_RealBrowser_EndToEnd` runs the complete flow:

1. Unauthenticated `/Permissions` → redirected to Login
2. Admin login
3. Create a dedicated E2E project, configure its database connection, **Test Connection**, Save
4. Edit the project and verify stored DB credentials remain masked (empty password field, dot placeholder)
5. Open Permissions → New Direct Permission → verify **real** database tables are discovered for the project
6. Select table/action/effect, save, verify the permission appears in the grid
7. Create a project-scoped Role, assign the permission to it
8. Assign the Role to a user, verify a duplicate assignment is idempotent (no duplicate row)
9. Verify Direct vs Role rows are distinguishable in the grid
10. Create a second project, verify table isolation (project #2 shows no tables from project #1) and probe cross-project rejection
11. Remove the UserRole and the Role Permission, verify the UI reflects the removal
12. Logout, verify `/Permissions` redirects to Login again

`ApiConnectionFlowE2ETests.ApiLifecycle_RealBrowser_EndToEnd` runs the complete Project → API →
Permissions lifecycle (Priority 10) against the deterministic `EnterpriseDeveloperPortal.TestApi`
fixture (no external/public API is used):

1. Admin login, create category + project
2. Configure API connection (Swagger URL, auth type `None`), **Test API Connection**, Save
3. **Discover API Resources** and verify discovered resources appear
4. Open Permissions, verify API resources appear in the resource dropdown (Resource Type = API)
5. Create a project-scoped Role, add an API permission, assign the Role to a user
6. Create a Direct User API permission and verify Direct/Role precedence
7. Verify cross-project API isolation (a second project cannot see/select the first project's API resources)
8. Remove the UserRole assignment and verify the role-based permission disappears
9. Cleanup: remove permissions/roles/projects/category created by the test
10. Logout, verify unauthenticated access redirects to Login

`ApiAuthModeMatrixE2ETests` focuses on the authentication-mode matrix via the real **Test API
Connection** UI control (not raw HTTP calls):

- **None** — connection + discovery succeed
- **Bearer** — valid token succeeds; invalid token fails safely
- **Basic** — valid username/password succeeds; invalid credentials fail safely
- **ApiKey** — valid key succeeds; invalid key fails safely
- **ClientCredentials** — existing OAuth2 client-credentials flow still succeeds (regression guard)

## Prerequisites

- SQL Server reachable at the server/credentials configured below (a local `.`/`sa` instance is assumed by default, matching `scripts/e2e-04-configure-env.ps1`).
- `EnterpriseDeveloperPortal.Web` must be buildable and runnable with `appsettings.Development.json` present (copy from `appsettings.Development.json.example`).
- `EnterpriseDeveloperPortal.TestApi` (the deterministic API fixture used by Priority 10 API tests) must be buildable; the test fixture starts it automatically alongside the Web app.
- An admin user must already be seeded in the dev database (username/password below).
- Playwright Chromium browser binaries installed (see below).

## Environment variables (no secrets are hard-coded)

| Variable | Default | Purpose |
|---|---|---|
| `E2E_BASE_URL` | `http://localhost:61936` | Base URL of the running Web app |
| `E2E_SKIP_APP_START` | `false` | Set to `true` if you start the Web app yourself instead of letting the fixture launch it |
| `E2E_ADMIN_USER` | `admin` | Admin username used to sign in |
| `E2E_ADMIN_PASSWORD` | `Admin@123` | Admin password used to sign in — **override via environment variable in real environments** |
| `E2E_HEADLESS` | `true` | Set to `false` to watch the browser locally |
| `E2E_DB_SERVER` | `.` | SQL Server host used when configuring the E2E project's database connection |
| `E2E_DB_NAME` | `EnterpriseDeveloperPortal_ExplorerTestDb` | Database name used for the E2E project's connection |
| `E2E_DB_USER` | `sa` | SQL login used for the E2E project's connection |
| `E2E_DB_PASSWORD` | `sa` | SQL password used for the E2E project's connection — **never logged, never committed** |
| `E2E_TEST_API_BASE_URL` | `http://localhost:61937` | Base URL of the deterministic `EnterpriseDeveloperPortal.TestApi` fixture used for API connection/discovery/authorization tests |

Set these via your shell, a local (untracked) `.env`-style script, or CI secrets — never commit
real values into source control.

## Running the tests

```powershell
# 1. Restore/build
dotnet build EnterpriseDeveloperPortal.sln

# 2. Install Playwright's Chromium browser (one-time, or after Microsoft.Playwright version bumps)
pwsh tests/EnterpriseDeveloperPortal.E2E/bin/Debug/net9.0/playwright.ps1 install chromium
# If pwsh/playwright.ps1 is unavailable, use:
#   dotnet tool install --global Microsoft.Playwright.CLI
#   playwright install chromium

# 3. Run the E2E test (the fixture will `dotnet run` the Web project automatically)
dotnet test tests/EnterpriseDeveloperPortal.E2E/EnterpriseDeveloperPortal.E2E.csproj
```

### Manual application startup (alternative to automatic startup)

By default the test fixture starts `EnterpriseDeveloperPortal.Web` itself via `dotnet run` and
waits for it to respond. If you prefer to start it yourself (e.g. from Visual Studio with a
debugger attached), start the Web project so it listens on `http://localhost:61936` (or set
`E2E_BASE_URL` to match), then run the tests with `E2E_SKIP_APP_START=true`.

The same applies to `EnterpriseDeveloperPortal.TestApi`: the fixture starts it automatically on
`http://localhost:61937` (or `E2E_TEST_API_BASE_URL`). When `E2E_SKIP_APP_START=true`, start both
processes yourself before running the tests.

## Diagnostics on failure

On any assertion/step failure the test automatically captures, under
`bin/<config>/net9.0/e2e-artifacts/<TestName>/`:

- A full-page screenshot (`FAILURE_<step>.png`)
- A Playwright trace (`trace_<step>.zip`) — open with `npx playwright show-trace trace_x.zip` or the [Playwright Trace Viewer](https://trace.playwright.dev/)
- Console errors and failed/4xx/5xx network requests are written to the xUnit test output (URLs, methods, and status codes only — **response/request bodies and passwords are never logged**)

## Test data & cleanup

- All test data is uniquely named per run (`E2E-Project-<8charGuid>-A/B`, `E2E-Role-<8charGuid>`) so it never collides with real/production data.
- No pre-existing projects, users, roles, or permissions are ever modified or deleted.
- The test attempts best-effort cleanup of the projects it creates via the existing `/Projects/Delete` action in a `finally` block. If cleanup fails (e.g. the app crashed mid-test), manually remove any projects prefixed `E2E-Project-` from the Projects page.
