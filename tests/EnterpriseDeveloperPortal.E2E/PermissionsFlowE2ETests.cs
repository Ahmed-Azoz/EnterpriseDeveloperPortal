using System.Text.Json;
using EnterpriseDeveloperPortal.E2E.Diagnostics;
using EnterpriseDeveloperPortal.E2E.Fixtures;
using Microsoft.Playwright;
using Xunit;
using Xunit.Abstractions;

namespace EnterpriseDeveloperPortal.E2E;

/// <summary>
/// Real-browser (Chromium) end-to-end test that drives the live EnterpriseDeveloperPortal.Web
/// application exactly as a human admin would: no HTTP mocking, no in-memory TestServer, no
/// short-circuiting of authorization/business logic.
///
/// Covers, in order:
///   1. Unauthenticated /Permissions redirects to Login
///   2. Admin login
///   3. Create a dedicated E2E project + configure its database connection + Test Connection + Save
///   4. Edit project and verify stored credentials remain masked
///   5. Open Permissions, create a New Direct Permission against real discovered DB tables
///   6. Verify the permission appears in the permissions grid
///   7. Create a project-scoped Role, assign the permission to it
///   8. Assign the Role to a user, verify duplicate assignment is idempotent
///   9. Verify Direct vs Role rows in the grid
///  10. Create a second E2E project, verify table isolation and cross-project assignment rejection
///  11. Remove the UserRole and the Role Permission, verify UI updates
///  12. Logout, verify /Permissions redirects to Login again
///
/// Test data is uniquely named per run (GUID suffix) so it never collides with real data, and
/// created projects/roles are removed at the end via the existing delete UI where safe.
/// </summary>
[Collection(WebAppCollection.Name)]
public sealed class PermissionsFlowE2ETests
{
    private readonly WebAppFixture _fixture;
    private readonly ITestOutputHelper _output;
    private readonly string _runId = Guid.NewGuid().ToString("N")[..8];

    public PermissionsFlowE2ETests(WebAppFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [Fact]
    public async Task FullPermissionsLifecycle_RealBrowser_EndToEnd()
    {
        var project1Name = $"E2E-Project-{_runId}-A";
        var project2Name = $"E2E-Project-{_runId}-B";
        var role1Name = $"E2E-Role-{_runId}";
        string? createdProject1Id = null;
        string? createdProject2Id = null;
        string? createdRole1Id = null;
        string? createdRole2Id = null;
        string? createdRoleAssignablePermissionId = null;
        string? createdCategoryName = null;
        // Admin user assigned to the role/permission for this run; reuses the admin account
        // itself (created via login) so no additional user provisioning is required.

        await using var context = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();
        await using var diag = new DiagnosticsCollector(page, context, _output, nameof(FullPermissionsLifecycle_RealBrowser_EndToEnd));
        await diag.StartTracingAsync();

        string step = "init";
        try
        {
            // ── Step 1: Unauthenticated /Permissions -> Login redirect ──────────────
            step = "Unauthenticated /Permissions redirects to Login";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForURLAsync(url => url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase));
            Assert.Contains("/Account/Login", page.Url, StringComparison.OrdinalIgnoreCase);
            _output.WriteLine($"[OK] {step}. URL: {page.Url}");

            // ── Step 2: Admin login ──────────────────────────────────────────────────
            step = "Admin login";
            await page.FillAsync("#UserName", _fixture.AdminUser);
            await page.FillAsync("#Password", _fixture.AdminPassword);
            await page.ClickAsync("button[type=submit]");
            await page.WaitForURLAsync(url => !url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 15000 });
            Assert.DoesNotContain("/Account/Login", page.Url, StringComparison.OrdinalIgnoreCase);
            _output.WriteLine($"[OK] {step}. URL: {page.Url}");

            // ── Step 3: Open Projects, ensure an E2E category exists, create dedicated E2E project #1 ──
            // CreateProjectCommandValidator requires a non-empty CategoryId, so a category must
            // exist before a project can be created via the real UI. The Projects page does not
            // currently surface a "New Category" control, so the category is created through the
            // real /Projects/CreateCategory endpoint via the loaded page's own fetch + antiforgery
            // token (still a real browser-driven, real-DB write — not a mocked HTTP call).
            step = "Create E2E category";
            var categoryName = $"E2E-Category-{_runId}";
            await page.GotoAsync(_fixture.BaseUrl + "/Projects");
            var categoryCreateResponse = await page.EvaluateAsync<JsonElement>(@"
                async ({ name }) => {
                    var xsrf = document.querySelector('meta[name=""xsrf-token""]')?.getAttribute('content') || '';
                    var fd = new FormData();
                    fd.append('Name', name);
                    fd.append('Description', 'Created by Playwright E2E test - safe to delete');
                    var res = await fetch('/Projects/CreateCategory', {
                        method: 'POST',
                        body: fd,
                        headers: { 'X-XSRF-TOKEN': xsrf }
                    });
                    var json = await res.json().catch(() => null);
                    return { status: res.status, ok: res.ok, body: json };
                }",
                new { name = categoryName });
            Assert.True(categoryCreateResponse.GetProperty("ok").GetBoolean(),
                $"Category creation failed with status {categoryCreateResponse.GetProperty("status").GetInt32()}");
            createdCategoryName = categoryName;
            _output.WriteLine($"[OK] {step}: {categoryName}");

            step = "Create E2E project #1";
            await page.GotoAsync(_fixture.BaseUrl + "/Projects");
            await page.ClickAsync("#btnCreate");
            await page.WaitForSelectorAsync("#entityModal.show, #entityModal[style*='display: block']", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.FillAsync("#entityModal input[name=Name]", project1Name);
            await page.FillAsync("#entityModal textarea[name=Description]", "Created by Playwright E2E test - safe to delete");
            await page.SelectOptionAsync("#entityModal select[name=CategoryId]", new SelectOptionValue { Label = categoryName });
            await page.ClickAsync("#entityModal button[type=submit]");
            await page.WaitForSelectorAsync("#entityModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine($"[OK] {step}");

            // Locate the newly created project row/details link via the DataTable.
            await E2ECleanupHelper.GotoProjectsAndWaitForGridAsync(page, _fixture.BaseUrl);
            var detailsLink = page.Locator("tr", new PageLocatorOptions { HasText = project1Name })
                .Locator("a[href*='/Projects/Details']");
            await detailsLink.WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });
            var href = await detailsLink.GetAttributeAsync("href");
            createdProject1Id = ExtractQueryId(href);
            Assert.False(string.IsNullOrEmpty(createdProject1Id));
            _output.WriteLine($"[OK] Project #1 created. Id: {createdProject1Id}");

            // ── Step 4: Configure project database, Test Connection, Save ───────────
            step = "Configure project database connection";
            await detailsLink.ClickAsync();
            await page.WaitForSelectorAsync(".tab-pane.show.active [data-testid=db-server]", new PageWaitForSelectorOptions { Timeout = 10000 });
            var activeTab = page.Locator(".tab-pane.show.active");
            await activeTab.Locator("select[name=DatabaseProvider]").SelectOptionAsync("SqlServer");
            await activeTab.Locator("[data-testid=db-server]").FillAsync(Environment.GetEnvironmentVariable("E2E_DB_SERVER") ?? ".");
            await activeTab.Locator("[data-testid=db-name]").FillAsync(Environment.GetEnvironmentVariable("E2E_DB_NAME") ?? "EnterpriseDeveloperPortal_ExplorerTestDb");
            await activeTab.Locator("[data-testid=db-username]").FillAsync(Environment.GetEnvironmentVariable("E2E_DB_USER") ?? "sa");
            var dbPassword = Environment.GetEnvironmentVariable("E2E_DB_PASSWORD") ?? "sa";
            await activeTab.Locator("[data-testid=db-password]").FillAsync(dbPassword);

            step = "Test Connection";
            await activeTab.Locator("[data-testid=btn-test-db-connection]").ClickAsync();
            await page.WaitForSelectorAsync(".toast-body", new PageWaitForSelectorOptions { Timeout = 15000 });
            var testConnToast = await page.Locator(".toast-body").First.TextContentAsync();
            _output.WriteLine($"[INFO] Test Connection result: {testConnToast}");

            step = "Save project database connection";
            await activeTab.Locator("[data-testid=btn-save-db-connection]").ClickAsync();
            await Task.Delay(1000); // allow save toast/DOM refresh
            _output.WriteLine($"[OK] {step}");

            // ── Step 5: Edit project and verify credentials remain masked ───────────
            step = "Verify stored credentials remain masked on reload";
            await page.ReloadAsync();
            await page.WaitForSelectorAsync(".tab-pane.show.active [data-testid=db-password]", new PageWaitForSelectorOptions { Timeout = 10000 });
            var activeTabAfterReload = page.Locator(".tab-pane.show.active");
            var passwordFieldValue = await activeTabAfterReload.Locator("[data-testid=db-password]").InputValueAsync();
            Assert.True(string.IsNullOrEmpty(passwordFieldValue), "Password field must never round-trip the actual stored value to the browser.");
            var passwordPlaceholder = await activeTabAfterReload.Locator("[data-testid=db-password]").GetAttributeAsync("placeholder");
            Assert.Contains("•", passwordPlaceholder ?? string.Empty);
            _output.WriteLine("[OK] Password masked (empty value, dot placeholder). Never logging actual password.");

            // ── Step 6: Open Permissions, New Direct Permission ─────────────────────
            step = "Open Permissions page";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync("#btnNewDirectPermission", new PageWaitForSelectorOptions { Timeout = 10000 });

            step = "Open New Direct Permission modal";
            await page.ClickAsync("#btnNewDirectPermission");
            await page.WaitForSelectorAsync("#directPermissionModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });

            step = "Select project in Direct Permission modal";
            await page.SelectOptionAsync("#dpProject", new SelectOptionValue { Label = project1Name });

            step = "Verify real database tables are loaded";
            await page.WaitForFunctionAsync(
                "() => { var s = document.getElementById('dpTable'); return s && !s.disabled && s.options.length > 1; }",
                new PageWaitForFunctionOptions { Timeout = 20000 });
            var tableOptionCount = await page.Locator("#dpTable option").CountAsync();
            Assert.True(tableOptionCount > 1, "Expected real database tables to populate the table dropdown.");
            _output.WriteLine($"[OK] {tableOptionCount - 1} real database table(s) discovered for project #1.");

            step = "Select table/action/effect and select a user";
            await page.SelectOptionAsync("#dpUser", new SelectOptionValue { Index = 1 });
            await page.SelectOptionAsync("#dpTable", new SelectOptionValue { Index = 1 });
            var selectedTableName = await page.Locator("#dpTable").InputValueAsync();
            await page.SelectOptionAsync("#dpAction", "SELECT");
            await page.SelectOptionAsync("#dpEffect", "1"); // Allow

            step = "Save direct permission";
            await page.ClickAsync("#dpSaveBtn");
            await page.WaitForSelectorAsync("#directPermissionModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine($"[OK] Direct permission saved for table '{selectedTableName}'.");

            // ── Step 7: Verify permission appears in grid ───────────────────────────
            step = "Verify permission appears in grid";
            await page.WaitForSelectorAsync($"#permissionsGridBody tr:has-text('{selectedTableName}')", new PageWaitForSelectorOptions { Timeout = 10000 });
            _output.WriteLine("[OK] Direct permission visible in grid.");

            // ── Step 8: Create project-scoped Role ──────────────────────────────────
            step = "Create project-scoped role";
            await page.ClickAsync("#btnNewRole");
            await page.WaitForSelectorAsync("#roleEditModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#roleProjectId", new SelectOptionValue { Label = project1Name });
            await page.FillAsync("#roleName", role1Name);
            await page.ClickAsync("#roleSaveBtn");
            await page.WaitForSelectorAsync("#roleEditModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine($"[OK] Role '{role1Name}' created.");

            // ── Step 9: Select project in tree, select role, assign permission ──────
            step = "Select project in left tree";
            await page.WaitForSelectorAsync(".proj-item", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.Locator(".proj-item", new PageLocatorOptions { HasText = project1Name }).Locator(".proj-link").ClickAsync();
            await page.WaitForSelectorAsync("#projectName:has-text('" + project1Name + "')", new PageWaitForSelectorOptions { Timeout = 10000 });

            step = "Select role in left tree";
            await page.Locator($".role-select-item[data-name='{role1Name}']").ClickAsync();
            createdRole1Id = await page.Locator($".role-select-item[data-name='{role1Name}']").GetAttributeAsync("data-id");

            // Direct (per-user) permissions can never be assigned to a role
            // and the grid always renders them as "Direct" regardless. Create a separate,
            // role-assignable permission via "New Permission" so it can be linked to the role and
            // appear in the grid attributed to the role's name.
            step = "Create role-assignable permission";
            await page.ClickAsync("#btnNewPermission");
            await page.WaitForSelectorAsync("#permissionEditModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.WaitForFunctionAsync(
                "() => { var s = document.getElementById('permTableSelect'); return s && s.options.length > 1 && s.options[1].value !== ''; }",
                new PageWaitForFunctionOptions { Timeout = 20000 });
            await page.SelectOptionAsync("#permTableSelect", new SelectOptionValue { Index = 1 });
            await page.SelectOptionAsync("#permAction", "SELECT");
            await page.SelectOptionAsync("#permEffect", "1"); // Allow
            await page.ClickAsync("#permSaveBtn");
            await page.WaitForSelectorAsync("#permissionEditModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine("[OK] Role-assignable permission created.");

            await page.WaitForSelectorAsync(".perm-role-toggle", new PageWaitForSelectorOptions { Timeout = 10000 });

            step = "Assign permission to role";
            var toggle = page.Locator(".perm-role-toggle").First;
            await toggle.CheckAsync();
            await Task.Delay(500);
            Assert.True(await toggle.IsCheckedAsync());
            _output.WriteLine("[OK] Permission assigned to role.");

            // ── Step 10: Assign Role to User, verify idempotency ────────────────────
            step = "Assign role to user";
            await page.SelectOptionAsync("#uraProjectSelect", new SelectOptionValue { Label = project1Name });
            await page.WaitForFunctionAsync("() => document.getElementById('uraUserSelect').options.length > 1", new PageWaitForFunctionOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#uraUserSelect", new SelectOptionValue { Index = 1 });
            await page.WaitForFunctionAsync("() => !document.getElementById('uraRoleSelect').disabled", new PageWaitForFunctionOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#uraRoleSelect", new SelectOptionValue { Label = role1Name });
            await page.ClickAsync("#btnAssignUserRole");
            await page.WaitForSelectorAsync($"#userRoleTableBody tr:has-text('{role1Name}')", new PageWaitForSelectorOptions { Timeout = 10000 });
            var rowCountAfterFirstAssign = await page.Locator($"#userRoleTableBody tr:has-text('{role1Name}')").CountAsync();
            _output.WriteLine($"[OK] Role assigned to user. Row count: {rowCountAfterFirstAssign}");

            step = "Verify duplicate UserRole assignment is idempotent";
            await page.ClickAsync("#btnAssignUserRole"); // re-submit same selection
            await Task.Delay(1000);
            var rowCountAfterDuplicateAssign = await page.Locator($"#userRoleTableBody tr:has-text('{role1Name}')").CountAsync();
            Assert.Equal(rowCountAfterFirstAssign, rowCountAfterDuplicateAssign);
            _output.WriteLine($"[OK] Duplicate assignment did not create a second row (count still {rowCountAfterDuplicateAssign}).");

            // ── Step 11: Verify Direct vs Role permissions in grid ──────────────────
            step = "Verify Direct vs Role rows in grid";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            // #permissionsGridBody always contains a "Loading…" <tr> placeholder immediately on
            // page load, before loadPermissionsGrid()'s fetch resolves. Waiting for a rendered
            // .badge (only present once real rows are painted) avoids racing that placeholder.
            await page.WaitForSelectorAsync("#permissionsGridBody .badge", new PageWaitForSelectorOptions { Timeout = 10000 });
            var directBadgeCount = await page.Locator("#permissionsGridBody .badge:has-text('Direct')").CountAsync();
            var roleBadgeCount = await page.Locator($"#permissionsGridBody .badge:has-text('{role1Name}')").CountAsync();
            Assert.True(directBadgeCount > 0, "Expected at least one Direct permission row.");
            Assert.True(roleBadgeCount > 0, "Expected at least one Role-based permission row.");
            _output.WriteLine($"[OK] Grid shows {directBadgeCount} Direct row(s) and {roleBadgeCount} '{role1Name}' row(s).");

            // ── Step 12: Second project, table isolation, cross-project rejection ───
            step = "Create second E2E project";
            await E2ECleanupHelper.GotoProjectsAndWaitForGridAsync(page, _fixture.BaseUrl);
            await page.ClickAsync("#btnCreate");
            await page.WaitForSelectorAsync("#entityModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.FillAsync("#entityModal input[name=Name]", project2Name);
            await page.SelectOptionAsync("#entityModal select[name=CategoryId]", new SelectOptionValue { Label = categoryName });
            await page.ClickAsync("#entityModal button[type=submit]");
            await page.WaitForSelectorAsync("#entityModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });

            await E2ECleanupHelper.GotoProjectsAndWaitForGridAsync(page, _fixture.BaseUrl);
            var detailsLink2 = page.Locator("tr", new PageLocatorOptions { HasText = project2Name }).Locator("a[href*='/Projects/Details']");
            await detailsLink2.WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });
            var href2 = await detailsLink2.GetAttributeAsync("href");
            createdProject2Id = ExtractQueryId(href2);
            _output.WriteLine($"[OK] Project #2 created. Id: {createdProject2Id}");

            step = "Verify table isolation for second (unconfigured) project";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync("#btnNewDirectPermission", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.ClickAsync("#btnNewDirectPermission");
            await page.WaitForSelectorAsync("#directPermissionModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#dpProject", new SelectOptionValue { Label = project2Name });
            await page.WaitForFunctionAsync("() => { var s = document.getElementById('dpTable'); return s && !s.disabled; }", new PageWaitForFunctionOptions { Timeout = 15000 });
            var project2TableCount = await page.Locator("#dpTable option").CountAsync();
            // Project #2 has no DB connection configured, so it should show no real tables
            // (isolated from project #1's tables), confirming per-project table scoping.
            Assert.True(project2TableCount <= 1, "Unconfigured project #2 must not show project #1's tables (isolation check).");
            _output.WriteLine($"[OK] Project #2 shows {project2TableCount - (project2TableCount > 0 ? 1 : 0)} tables, confirming isolation from project #1.");
            // Use the modal's own Cancel button rather than Escape: this modal's markup is
            // re-injected into #directPermissionModalPlaceholder via innerHTML on every open, and
            // the Escape-key dismissal is not reliably wired up for the freshly-injected instance,
            // leaving a stale backdrop that intercepts subsequent clicks (e.g. #btnNewRole).
            await page.ClickAsync("#directPermissionModal button[data-bs-dismiss=modal]");
            await page.WaitForSelectorAsync("#directPermissionModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            await Task.Delay(300);

            step = "Create role in second project";
            var role2Name = $"E2E-Role-{_runId}-B";
            await page.ClickAsync("#btnNewRole");
            await page.WaitForSelectorAsync("#roleEditModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#roleProjectId", new SelectOptionValue { Label = project2Name });
            await page.FillAsync("#roleName", role2Name);
            await page.ClickAsync("#roleSaveBtn");
            await page.WaitForSelectorAsync("#roleEditModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine($"[OK] Role '{role2Name}' created in project #2.");

            await page.WaitForSelectorAsync(".role-select-item", new PageWaitForSelectorOptions { Timeout = 10000 });
            var role2IdHandle = await page.Locator($".role-select-item[data-name='{role2Name}']").GetAttributeAsync("data-id");
            createdRole2Id = role2IdHandle;

            step = "Verify cross-project assignment is rejected";
            // Attempt to assign project #1's role-assignable permission to project #2's role
            // (real IDs, real DB rows) — this must be rejected by AssignPermissionToRoleCommandHandler's
            // project-scope check, not merely fail due to malformed input.
            await page.Locator(".proj-item", new PageLocatorOptions { HasText = project1Name }).Locator(".proj-link").ClickAsync();
            await page.WaitForSelectorAsync("#projectName:has-text('" + project1Name + "')", new PageWaitForSelectorOptions { Timeout = 10000 });
            var project1PermissionIdHandle = await page.EvaluateAsync<string>("() => (window.currentPermissions && window.currentPermissions.length) ? window.currentPermissions.find(p => !p.subjectUserId)?.id : null");
            Assert.False(string.IsNullOrEmpty(project1PermissionIdHandle), "Expected a role-assignable permission id from project #1 for the cross-project probe.");
            createdRoleAssignablePermissionId = project1PermissionIdHandle;

            var crossProjectResponse = await page.EvaluateAsync<JsonElement>(@"
                async ({ roleId, permissionId }) => {
                    var xsrf = document.querySelector('meta[name=""xsrf-token""]')?.getAttribute('content') || '';
                    var res = await fetch('/Permissions/AssignPermissionToRole', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': xsrf, 'X-Requested-With': 'XMLHttpRequest' },
                        body: JSON.stringify({ RoleId: roleId, PermissionId: permissionId })
                    });
                    var json = await res.json().catch(() => null);
                    return { status: res.status, body: json };
                }",
                new { roleId = role2IdHandle, permissionId = project1PermissionIdHandle });
            Assert.Equal(400, crossProjectResponse.GetProperty("status").GetInt32());
            _output.WriteLine($"[OK] Cross-project assignment rejected with HTTP {crossProjectResponse.GetProperty("status").GetInt32()} (validation error, not a crash).");

            // ── Step 13: Remove UserRole, Remove Role Permission, verify UI updates ──
            step = "Remove UserRole assignment";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync($"#userRoleTableBody tr:has-text('{role1Name}')", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.Locator($"#userRoleTableBody tr:has-text('{role1Name}') button[data-action=delete], #userRoleTableBody tr:has-text('{role1Name}') .ura-remove-btn").First.ClickAsync();
            // Removal is destructive and routed through adminConfirm(), which opens the shared
            // #confirmModal and only proceeds once #confirmModalOk is clicked.
            await page.WaitForSelectorAsync("#confirmModal.show", new PageWaitForSelectorOptions { Timeout = 5000 });
            await page.Locator("#confirmModalOk").ClickAsync();
            await Task.Delay(1000);
            var rowCountAfterRemove = await page.Locator($"#userRoleTableBody tr:has-text('{role1Name}')").CountAsync();
            Assert.Equal(0, rowCountAfterRemove);
            _output.WriteLine("[OK] UserRole assignment removed; UI updated (row count 0).");

            step = "Remove Role Permission";
            await page.Locator(".proj-item", new PageLocatorOptions { HasText = project1Name }).Locator(".proj-link").ClickAsync();
            await page.WaitForSelectorAsync(".role-select-item", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.Locator($".role-select-item[data-name='{role1Name}']").ClickAsync();
            await page.WaitForSelectorAsync(".perm-role-toggle", new PageWaitForSelectorOptions { Timeout = 10000 });
            var toggleAfter = page.Locator(".perm-role-toggle").First;
            await toggleAfter.UncheckAsync();
            await Task.Delay(500);
            Assert.False(await toggleAfter.IsCheckedAsync());
            _output.WriteLine("[OK] Role permission removed; checkbox unchecked.");

            // ── Step 14: Logout, /Permissions -> Login redirect ─────────────────────
            step = "Logout";
            // /Account/Logout is POST-only and antiforgery-protected (see _Topbar.cshtml); a
            // plain GET navigation returns 405 and never actually signs the user out. Drive the
            // real "Sign out" UI control instead, matching what an actual admin would click.
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.ClickAsync("#userMenuBtn");
            await page.ClickAsync("form[action='/Account/Logout'] button[type=submit]");
            await page.WaitForURLAsync(url => url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 10000 });
            _output.WriteLine("[OK] Logout via Sign out button.");

            step = "Verify /Permissions redirects to Login after logout";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForURLAsync(url => url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 10000 });
            Assert.Contains("/Account/Login", page.Url, StringComparison.OrdinalIgnoreCase);
            _output.WriteLine("[OK] Post-logout /Permissions redirects to Login. Full E2E flow PASSED with real Chromium browser.");
        }
        catch (Exception ex)
        {
            await diag.OnFailureAsync(step, ex);
            throw;
        }
        finally
        {
            await CleanupAsync(page, createdProject1Id, createdProject2Id, createdRole1Id, createdRole2Id, createdRoleAssignablePermissionId, createdCategoryName);
        }
    }

    /// <summary>
    /// Cleans up every entity this test creates via the real application POST endpoints
    /// (never GET navigation, since delete actions are POST-only and antiforgery-protected).
    /// Order respects dependencies: role-permission link -> role-assignable permission -> direct
    /// permissions (discovered per project) -> roles -> projects -> category. Any leftover
    /// direct-permission rows are discovered dynamically via /Permissions/ProjectPermissions so
    /// cleanup does not rely solely on manually tracked ids. Failures are never swallowed.
    /// </summary>
    private async Task CleanupAsync(IPage page, string? project1Id, string? project2Id, string? role1Id, string? role2Id, string? roleAssignablePermissionId, string? categoryName)
    {
        var results = new List<E2ECleanupHelper.CleanupResult>();
        await E2ECleanupHelper.EnsureLoggedInAsync(page, _fixture.BaseUrl, _fixture.AdminUser, _fixture.AdminPassword);

        // 1) Discover and remove any remaining direct/role permissions for each created project
        //    (covers the direct permission and the role-assignable permission even if the UI
        //    steps that manually removed the role-permission link or user-role link did not run,
        //    e.g. due to an earlier assertion failure).
        foreach (var (projectId, label) in new[] { (project1Id, "project #1"), (project2Id, "project #2") })
        {
            if (string.IsNullOrEmpty(projectId)) continue;
            try
            {
                var permsJson = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl, "/Permissions/ProjectPermissions?projectId=" + projectId);
                foreach (var perm in permsJson.EnumerateArray())
                {
                    var permId = perm.GetProperty("id").GetGuid();
                    results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Permissions/DeletePermission", permId, $"Permission {permId} ({label})"));
                }
            }
            catch (Exception ex)
            {
                results.Add(new E2ECleanupHelper.CleanupResult($"Discover permissions for {label}", "/Permissions/ProjectPermissions", false, 0, ex.Message));
            }
        }

        // 2) Remove roles.
        foreach (var (roleId, label) in new[] { (role1Id, "role #1"), (role2Id, "role #2") })
        {
            if (string.IsNullOrEmpty(roleId)) continue;
            results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Permissions/DeleteRole", Guid.Parse(roleId), $"Role {roleId} ({label})"));
        }

        // 3) Remove projects.
        foreach (var (projectId, label) in new[] { (project1Id, "project #1"), (project2Id, "project #2") })
        {
            if (string.IsNullOrEmpty(projectId)) continue;
            results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Projects/Delete", Guid.Parse(projectId), $"Project {projectId} ({label})"));
        }

        // 4) Remove the category last (depends on no active projects referencing it).
        if (!string.IsNullOrEmpty(categoryName))
        {
            try
            {
                var catId = await E2ECleanupHelper.ResolveCategoryIdByNameAsync(page, _fixture.BaseUrl, categoryName);
                if (catId.HasValue)
                {
                    results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Projects/DeleteCategory", catId.Value, $"Category '{categoryName}'"));
                }
                else
                {
                    results.Add(new E2ECleanupHelper.CleanupResult($"Category '{categoryName}'", "/Projects/DeleteCategory", false, 0, "Could not resolve category id for cleanup."));
                }
            }
            catch (Exception ex)
            {
                results.Add(new E2ECleanupHelper.CleanupResult($"Category '{categoryName}'", "/Projects/DeleteCategory", false, 0, ex.Message));
            }
        }

        E2ECleanupHelper.ReportAndThrowOnFailure(_output, results);
    }

    private static string? ExtractQueryId(string? href)
    {
        if (string.IsNullOrEmpty(href)) return null;
        var idx = href.IndexOf("id=", StringComparison.OrdinalIgnoreCase);
        return idx == -1 ? null : href[(idx + 3)..];
    }
}
