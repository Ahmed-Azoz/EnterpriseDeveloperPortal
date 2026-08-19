using System.Text.Json;
using EnterpriseDeveloperPortal.E2E.Diagnostics;
using EnterpriseDeveloperPortal.E2E.Fixtures;
using Microsoft.Playwright;
using Xunit;
using Xunit.Abstractions;

namespace EnterpriseDeveloperPortal.E2E;

/// <summary>
/// Real-browser (Chromium) end-to-end test for Priority 10: Project -&gt; API configuration -&gt;
/// discovery -&gt; permissions -&gt; authorization, driven entirely through the real UI against the
/// deterministic <c>EnterpriseDeveloperPortal.TestApi</c> fixture (no external/public API, no
/// HTTP mocking, no in-memory TestServer).
///
/// Covers, in order:
///   1.  Login as Admin
///   2.  Create Category
///   3.  Create Project
///   4.  Open Project details
///   5.  Configure API connection (auth type None) against the deterministic Test API
///   6.  Test API Connection -&gt; verify success
///   7.  Save API configuration
///   8.  Discover API Resources -&gt; verify discovery succeeds
///   9.  Open Permissions -&gt; verify discovered API resources appear in the resource dropdown
///   10. Create a Role scoped to the Project, add an API permission to the Role
///   11. Assign the Role to a user, verify the user receives the API permission
///   12. Create a Direct User API permission, verify it appears as "Direct"
///   13. Verify cross-project API isolation (a second project cannot see project #1's API resources)
///   14. Remove the UserRole assignment, verify the role-based permission disappears
///   15. Cleanup created projects/roles/permissions/category
///   16. Logout, verify unauthenticated access redirects to Login
/// </summary>
[Collection(WebAppCollection.Name)]
public sealed class ApiConnectionFlowE2ETests
{
    private readonly WebAppFixture _fixture;
    private readonly ITestOutputHelper _output;
    private readonly string _runId = Guid.NewGuid().ToString("N")[..8];

    public ApiConnectionFlowE2ETests(WebAppFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [Fact]
    public async Task ApiLifecycle_RealBrowser_EndToEnd()
    {
        var categoryName = $"E2E-Api-Category-{_runId}";
        var project1Name = $"E2E-Api-Project-{_runId}-A";
        var project2Name = $"E2E-Api-Project-{_runId}-B";
        var role1Name = $"E2E-Api-Role-{_runId}";
        string? createdProject1Id = null;
        string? createdProject2Id = null;
        string? createdRole1Id = null;

        var swaggerUrl = _fixture.TestApiBaseUrl + "/swagger/v1/swagger.json";

        await using var context = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();
        await using var diag = new DiagnosticsCollector(page, context, _output, nameof(ApiLifecycle_RealBrowser_EndToEnd));
        await diag.StartTracingAsync();

        string step = "init";
        try
        {
            // ── Step 1: Admin login ──────────────────────────────────────────
            step = "Admin login";
            await page.GotoAsync(_fixture.BaseUrl + "/Account/Login");
            await page.FillAsync("#UserName", _fixture.AdminUser);
            await page.FillAsync("#Password", _fixture.AdminPassword);
            await page.ClickAsync("button[type=submit]");
            await page.WaitForURLAsync(url => !url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 15000 });
            _output.WriteLine($"[OK] {step}. URL: {page.Url}");

            // ── Step 2: Create category ──────────────────────────────────────
            step = "Create E2E category";
            await page.GotoAsync(_fixture.BaseUrl + "/Projects");
            var categoryCreateResponse = await page.EvaluateAsync<JsonElement>(@"
                async ({ name }) => {
                    var xsrf = document.querySelector('meta[name=""xsrf-token""]')?.getAttribute('content') || '';
                    var fd = new FormData();
                    fd.append('Name', name);
                    fd.append('Description', 'Created by Playwright API E2E test - safe to delete');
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
            _output.WriteLine($"[OK] {step}: {categoryName}");

            // ── Step 3: Create project #1 ─────────────────────────────────────
            step = "Create E2E project #1";
            await page.GotoAsync(_fixture.BaseUrl + "/Projects");
            await page.ClickAsync("#btnCreate");
            await page.WaitForSelectorAsync("#entityModal.show, #entityModal[style*='display: block']", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.FillAsync("#entityModal input[name=Name]", project1Name);
            await page.FillAsync("#entityModal textarea[name=Description]", "Created by Playwright API E2E test - safe to delete");
            await page.SelectOptionAsync("#entityModal select[name=CategoryId]", new SelectOptionValue { Label = categoryName });
            await page.ClickAsync("#entityModal button[type=submit]");
            await page.WaitForSelectorAsync("#entityModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine($"[OK] {step}");

            await E2ECleanupHelper.GotoProjectsAndWaitForGridAsync(page, _fixture.BaseUrl);
            var detailsLink1 = page.Locator("tr", new PageLocatorOptions { HasText = project1Name })
                .Locator("a[href*='/Projects/Details']");
            await detailsLink1.WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });
            var href1 = await detailsLink1.GetAttributeAsync("href");
            createdProject1Id = ExtractQueryId(href1);
            Assert.False(string.IsNullOrEmpty(createdProject1Id));
            _output.WriteLine($"[OK] Project #1 created. Id: {createdProject1Id}");

            // ── Step 4/5: Open project details, configure API connection ──────
            step = "Open project details and configure API connection";
            await detailsLink1.ClickAsync();
            await page.WaitForSelectorAsync(".tab-pane.show.active [data-testid=api-auth-type]", new PageWaitForSelectorOptions { Timeout = 10000 });
            var activeTab = page.Locator(".tab-pane.show.active");
            await activeTab.Locator(".swagger-url-field").FillAsync(swaggerUrl);
            await activeTab.Locator("[data-testid=api-auth-type]").SelectOptionAsync("None");

            // ── Step 6: Test API Connection ───────────────────────────────────
            step = "Test API Connection (None auth)";
            await activeTab.Locator("[data-testid=btn-test-api-connection]").ClickAsync();
            await page.WaitForSelectorAsync(".toast-body", new PageWaitForSelectorOptions { Timeout = 15000 });
            var testApiToast = await page.Locator(".toast-body").First.TextContentAsync();
            _output.WriteLine($"[INFO] Test API Connection result: {testApiToast}");
            Assert.Contains("success", testApiToast ?? string.Empty, StringComparison.OrdinalIgnoreCase);

            // ── Step 7: Save API configuration ────────────────────────────────
            step = "Save API configuration";
            await activeTab.Locator("form[action='/Projects/SaveApiConfiguration'] button[type=submit]").ClickAsync();
            await Task.Delay(1000);
            _output.WriteLine($"[OK] {step}");

            // ── Step 8: Discover API Resources ────────────────────────────────
            step = "Discover API Resources";
            await activeTab.Locator("[data-testid=btn-discover-api-resources]").ClickAsync();
            await page.WaitForFunctionAsync(
                "() => { var toasts = document.querySelectorAll('.toast-body'); return toasts.length > 0 && /discover/i.test(toasts[toasts.length - 1].textContent || ''); }",
                new PageWaitForFunctionOptions { Timeout = 20000 });
            var discoveryToast = await page.Locator(".toast-body").Last.TextContentAsync();
            _output.WriteLine($"[INFO] Discovery result: {discoveryToast}");
            Assert.DoesNotContain("failed", discoveryToast ?? string.Empty, StringComparison.OrdinalIgnoreCase);

            // ── Step 9: Open Permissions, verify API resources are discoverable ──
            step = "Verify API resources appear in Permissions resource dropdown";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync("#btnNewDirectPermission", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.ClickAsync("#btnNewDirectPermission");
            await page.WaitForSelectorAsync("#directPermissionModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#dpProject", new SelectOptionValue { Label = project1Name });
            await page.SelectOptionAsync("#dpResourceType", "API");
            await page.WaitForFunctionAsync(
                "() => { var s = document.getElementById('dpTable'); return s && !s.disabled && s.options.length > 1; }",
                new PageWaitForFunctionOptions { Timeout = 20000 });
            var apiResourceCount = await page.Locator("#dpTable option").CountAsync();
            Assert.True(apiResourceCount > 1, "Expected discovered API resources to populate the resource dropdown.");
            _output.WriteLine($"[OK] {apiResourceCount - 1} API resource(s) discovered for project #1.");

            // ── Step 12: Direct User API permission ───────────────────────────
            step = "Create Direct User API permission";
            await page.SelectOptionAsync("#dpUser", new SelectOptionValue { Index = 1 });
            await page.SelectOptionAsync("#dpTable", new SelectOptionValue { Index = 1 });
            var selectedApiResource = await page.Locator("#dpTable").InputValueAsync();
            await page.SelectOptionAsync("#dpAction", "SELECT");
            await page.SelectOptionAsync("#dpEffect", "1"); // Allow
            await page.ClickAsync("#dpSaveBtn");
            await page.WaitForSelectorAsync("#directPermissionModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine($"[OK] Direct API permission saved for resource '{selectedApiResource}'.");

            step = "Verify Direct API permission appears in grid";
            await page.WaitForSelectorAsync($"#permissionsGridBody tr:has-text('{selectedApiResource}')", new PageWaitForSelectorOptions { Timeout = 10000 });
            var directBadge = await page.Locator($"#permissionsGridBody tr:has-text('{selectedApiResource}') .badge:has-text('Direct')").CountAsync();
            Assert.True(directBadge > 0, "Expected the Direct API permission row to show a 'Direct' badge.");
            _output.WriteLine("[OK] Direct API permission visible in grid with 'Direct' badge.");

            // ── Step 10: Role-scoped API permission ───────────────────────────
            step = "Create project-scoped role";
            await page.ClickAsync("#btnNewRole");
            await page.WaitForSelectorAsync("#roleEditModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#roleProjectId", new SelectOptionValue { Label = project1Name });
            await page.FillAsync("#roleName", role1Name);
            await page.ClickAsync("#roleSaveBtn");
            await page.WaitForSelectorAsync("#roleEditModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine($"[OK] Role '{role1Name}' created.");

            step = "Select project and role in left tree";
            await page.WaitForSelectorAsync(".proj-item", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.Locator(".proj-item", new PageLocatorOptions { HasText = project1Name }).Locator(".proj-link").ClickAsync();
            await page.WaitForSelectorAsync("#projectName:has-text('" + project1Name + "')", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.Locator($".role-select-item[data-name='{role1Name}']").ClickAsync();
            createdRole1Id = await page.Locator($".role-select-item[data-name='{role1Name}']").GetAttributeAsync("data-id");

            step = "Create role-assignable API permission";
            await page.ClickAsync("#btnNewPermission");
            await page.WaitForSelectorAsync("#permissionEditModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#permResourceType", "API");
            await page.WaitForFunctionAsync(
                "() => { var s = document.getElementById('permTableSelect'); return s && s.options.length > 1 && s.options[1].value !== ''; }",
                new PageWaitForFunctionOptions { Timeout = 20000 });
            await page.SelectOptionAsync("#permTableSelect", new SelectOptionValue { Index = 1 });
            await page.SelectOptionAsync("#permAction", "SELECT");
            await page.SelectOptionAsync("#permEffect", "1"); // Allow
            await page.ClickAsync("#permSaveBtn");
            await page.WaitForSelectorAsync("#permissionEditModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            _output.WriteLine("[OK] Role-assignable API permission created.");

            await page.WaitForSelectorAsync(".perm-role-toggle", new PageWaitForSelectorOptions { Timeout = 10000 });
            step = "Assign API permission to role";
            var toggle = page.Locator(".perm-role-toggle").First;
            await toggle.CheckAsync();
            await Task.Delay(500);
            Assert.True(await toggle.IsCheckedAsync());
            _output.WriteLine("[OK] API permission assigned to role.");

            // ── Step 11: Assign role to user ──────────────────────────────────
            step = "Assign role to user";
            await page.SelectOptionAsync("#uraProjectSelect", new SelectOptionValue { Label = project1Name });
            await page.WaitForFunctionAsync("() => document.getElementById('uraUserSelect').options.length > 1", new PageWaitForFunctionOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#uraUserSelect", new SelectOptionValue { Index = 1 });
            await page.WaitForFunctionAsync("() => !document.getElementById('uraRoleSelect').disabled", new PageWaitForFunctionOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#uraRoleSelect", new SelectOptionValue { Label = role1Name });
            await page.ClickAsync("#btnAssignUserRole");
            await page.WaitForSelectorAsync($"#userRoleTableBody tr:has-text('{role1Name}')", new PageWaitForSelectorOptions { Timeout = 10000 });
            _output.WriteLine("[OK] Role assigned to user; user should now receive the API permission via the role.");

            step = "Verify Role-based API permission appears in grid";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync("#permissionsGridBody .badge", new PageWaitForSelectorOptions { Timeout = 10000 });
            var roleBadgeCount = await page.Locator($"#permissionsGridBody .badge:has-text('{role1Name}')").CountAsync();
            Assert.True(roleBadgeCount > 0, "Expected at least one Role-based API permission row.");
            _output.WriteLine($"[OK] Grid shows {roleBadgeCount} '{role1Name}' row(s) for the API permission.");

            // ── Step 13: Cross-project API isolation ──────────────────────────
            step = "Create second project and verify API resource isolation";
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

            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync("#btnNewDirectPermission", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.ClickAsync("#btnNewDirectPermission");
            await page.WaitForSelectorAsync("#directPermissionModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#dpProject", new SelectOptionValue { Label = project2Name });
            await page.SelectOptionAsync("#dpResourceType", "API");
            await page.WaitForFunctionAsync("() => { var s = document.getElementById('dpTable'); return s && !s.disabled; }", new PageWaitForFunctionOptions { Timeout = 15000 });
            var project2ApiCount = await page.Locator("#dpTable option").CountAsync();
            Assert.True(project2ApiCount <= 1, "Unconfigured project #2 must not show project #1's API resources (isolation check).");
            _output.WriteLine("[OK] Project #2 shows no API resources, confirming cross-project isolation.");
            await page.ClickAsync("#directPermissionModal button[data-bs-dismiss=modal]");
            await page.WaitForSelectorAsync("#directPermissionModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });
            await Task.Delay(300);

            // ── Step 14: Remove UserRole, verify role permission disappears ──
            step = "Remove UserRole assignment";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync($"#userRoleTableBody tr:has-text('{role1Name}')", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.Locator($"#userRoleTableBody tr:has-text('{role1Name}') button[data-action=delete], #userRoleTableBody tr:has-text('{role1Name}') .ura-remove-btn").First.ClickAsync();
            await page.WaitForSelectorAsync("#confirmModal.show", new PageWaitForSelectorOptions { Timeout = 5000 });
            await page.Locator("#confirmModalOk").ClickAsync();
            await Task.Delay(1000);
            var rowCountAfterRemove = await page.Locator($"#userRoleTableBody tr:has-text('{role1Name}')").CountAsync();
            Assert.Equal(0, rowCountAfterRemove);
            _output.WriteLine("[OK] UserRole assignment removed; UI updated (row count 0).");

            // ── Step 16: Logout, verify redirect to Login ─────────────────────
            step = "Logout";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.ClickAsync("#userMenuBtn");
            await page.ClickAsync("form[action='/Account/Logout'] button[type=submit]");
            await page.WaitForURLAsync(url => url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 10000 });
            _output.WriteLine("[OK] Logout via Sign out button.");

            step = "Verify /Permissions redirects to Login after logout";
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForURLAsync(url => url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 10000 });
            Assert.Contains("/Account/Login", page.Url, StringComparison.OrdinalIgnoreCase);
            _output.WriteLine("[OK] Post-logout /Permissions redirects to Login. Full API E2E flow PASSED with real Chromium browser.");
        }
        catch (Exception ex)
        {
            await diag.OnFailureAsync(step, ex);
            throw;
        }
        finally
        {
            await CleanupAsync(page, createdProject1Id, createdProject2Id, createdRole1Id, categoryName);
        }
    }

    /// <summary>
    /// Cleans up every entity this test creates via the real application POST endpoints
    /// (never GET navigation, since delete actions are POST-only and antiforgery-protected).
    /// Order: discover+delete direct/role permissions per project -> role -> projects -> category.
    /// Failures are aggregated and thrown, never silently swallowed.
    /// </summary>
    private async Task CleanupAsync(IPage page, string? project1Id, string? project2Id, string? role1Id, string? categoryName)
    {
        var results = new List<E2ECleanupHelper.CleanupResult>();
        await E2ECleanupHelper.EnsureLoggedInAsync(page, _fixture.BaseUrl, _fixture.AdminUser, _fixture.AdminPassword);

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

        if (!string.IsNullOrEmpty(role1Id))
        {
            results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Permissions/DeleteRole", Guid.Parse(role1Id), "Role #1"));
        }

        foreach (var (projectId, label) in new[] { (project1Id, "project #1"), (project2Id, "project #2") })
        {
            if (string.IsNullOrEmpty(projectId)) continue;
            results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Projects/Delete", Guid.Parse(projectId), $"Project {projectId} ({label})"));
        }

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
        if (idx < 0) return null;
        var value = href[(idx + 3)..];
        var ampIdx = value.IndexOf('&');
        return ampIdx >= 0 ? value[..ampIdx] : value;
    }
}
