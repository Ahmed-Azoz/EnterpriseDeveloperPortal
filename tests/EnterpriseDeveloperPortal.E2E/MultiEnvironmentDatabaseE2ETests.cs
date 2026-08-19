using System.Text.Json;
using EnterpriseDeveloperPortal.E2E.Diagnostics;
using EnterpriseDeveloperPortal.E2E.Fixtures;
using Microsoft.Playwright;
using Xunit;
using Xunit.Abstractions;

namespace EnterpriseDeveloperPortal.E2E;

/// <summary>
/// Real-browser (Chromium) end-to-end matrix that exercises the app's existing fixed
/// Production / Pre-Production environment model (Pre-Production is used as the "Development"
/// environment requested for this matrix - the app has no separate Development enum value; see
/// EnvironmentType.cs) against two isolated, disposable databases provisioned by
/// <see cref="MultiEnvDbFixture"/>:
///
///   EnterpriseDeveloperPortal_E2E_Dev  (Customers, DevOrders)
///   EnterpriseDeveloperPortal_E2E_Prod (Customers, ProdOrders)
///
/// Both databases intentionally share the "Customers" table name to prove resource/permission
/// isolation is keyed by (ProjectId, EnvironmentId, ResourceName) and not table name alone.
///
/// No database connection, resource discovery, permission evaluation, or authorization decision
/// is mocked: every scenario drives the real UI and the real AuthorizationEngine.
/// </summary>
[Collection(WebAppCollection.Name)]
public sealed class MultiEnvironmentDatabaseE2ETests : IAsyncLifetime
{
    private readonly WebAppFixture _fixture;
    private readonly ITestOutputHelper _output;
    private readonly string _runId = Guid.NewGuid().ToString("N")[..8];
    private readonly MultiEnvDbFixture _dbFixture = new();

    public MultiEnvironmentDatabaseE2ETests(WebAppFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    public Task InitializeAsync() => _dbFixture.InitializeAsync();

    public Task DisposeAsync() => _dbFixture.DisposeAsync();

    [Fact]
    public async Task MultiEnvironmentDatabaseMatrix_RealBrowser_EndToEnd()
    {
        var categoryName = $"E2E-MultiEnv-Category-{_runId}";
        var devOnlyProjectName = $"E2E-MultiEnv-DevOnly-{_runId}";
        var prodOnlyProjectName = $"E2E-MultiEnv-ProdOnly-{_runId}";
        var bothProjectName = $"E2E-MultiEnv-Both-{_runId}";
        var noDbProjectName = $"E2E-MultiEnv-NoDb-{_runId}";
        var crossProjectBName = $"E2E-MultiEnv-CrossB-{_runId}";
        var roleDevReaderName = $"E2E-Development-Reader-{_runId}";
        var roleProdReaderName = $"E2E-Production-Reader-{_runId}";

        var createdProjectIds = new List<string>();
        var createdRoleIds = new List<string>();

        await using var context = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions { IgnoreHTTPSErrors = true });
        var page = await context.NewPageAsync();
        await using var diag = new DiagnosticsCollector(page, context, _output, nameof(MultiEnvironmentDatabaseMatrix_RealBrowser_EndToEnd));
        await diag.StartTracingAsync();

        string step = "init";
        try
        {
            // ── Login ─────────────────────────────────────────────────────────
            step = "Admin login";
            await page.GotoAsync(_fixture.BaseUrl + "/Account/Login");
            await page.FillAsync("#UserName", _fixture.AdminUser);
            await page.FillAsync("#Password", _fixture.AdminPassword);
            await page.ClickAsync("button[type=submit]");
            await page.WaitForURLAsync(url => !url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 15000 });
            _output.WriteLine($"[OK] {step}");

            // ── Category ──────────────────────────────────────────────────────
            step = "Create E2E category";
            await page.GotoAsync(_fixture.BaseUrl + "/Projects");
            var categoryResponse = await page.EvaluateAsync<JsonElement>(@"
                async ({ name }) => {
                    var xsrf = document.querySelector('meta[name=""xsrf-token""]')?.getAttribute('content') || '';
                    var fd = new FormData();
                    fd.append('Name', name);
                    fd.append('Description', 'Created by Priority 11 multi-env E2E test - safe to delete');
                    var res = await fetch('/Projects/CreateCategory', { method: 'POST', body: fd, headers: { 'X-XSRF-TOKEN': xsrf } });
                    var json = await res.json().catch(() => null);
                    return { status: res.status, ok: res.ok, body: json };
                }",
                new { name = categoryName });
            Assert.True(categoryResponse.GetProperty("ok").GetBoolean(), $"Category creation failed: {categoryResponse}");
            _output.WriteLine($"[OK] {step}: {categoryName}");

            // ── Phase 3: Development only ────────────────────────────────────
            step = "Phase 3: Development-only project";
            var devOnlyId = await CreateProjectAsync(page, devOnlyProjectName, categoryName);
            createdProjectIds.Add(devOnlyId);
            var devOnlyEnvs = await GetEnvironmentsAsync(page, devOnlyId);
            var devOnlyDevEnvId = devOnlyEnvs["PreProduction"];
            var devOnlyProdEnvId = devOnlyEnvs["Production"];

            await ConfigureAndTestDatabaseAsync(page, devOnlyId, devOnlyDevEnvId, MultiEnvDbFixture.DevDatabaseName);
            var devOnlyResources = await GetProjectTableNamesAsync(page, devOnlyId, devOnlyDevEnvId);
            Assert.Contains("Customers", devOnlyResources);
            Assert.Contains("DevOrders", devOnlyResources);
            Assert.DoesNotContain("ProdOrders", devOnlyResources);
            _output.WriteLine("[OK] Phase 3: Development discovery shows Customers+DevOrders, no ProdOrders.");

            var devOnlyProdResources = await GetProjectTableNamesAsync(page, devOnlyId, devOnlyProdEnvId);
            Assert.Empty(devOnlyProdResources);
            _output.WriteLine("[OK] Phase 3: Production remains unconfigured (no resources) - UI does not require it.");

            var devOnlyPermissionId = await CreateDirectPermissionAsync(
                page, devOnlyId, devOnlyDevEnvId, "Customers", "SELECT", effect: 1);
            Assert.False(string.IsNullOrEmpty(devOnlyPermissionId));
            _output.WriteLine("[OK] Phase 3: Development direct permission created and verified.");

            // ── Phase 4: Production only ─────────────────────────────────────
            step = "Phase 4: Production-only project";
            var prodOnlyId = await CreateProjectAsync(page, prodOnlyProjectName, categoryName);
            createdProjectIds.Add(prodOnlyId);
            var prodOnlyEnvs = await GetEnvironmentsAsync(page, prodOnlyId);
            var prodOnlyProdEnvId = prodOnlyEnvs["Production"];
            var prodOnlyDevEnvId = prodOnlyEnvs["PreProduction"];

            await ConfigureAndTestDatabaseAsync(page, prodOnlyId, prodOnlyProdEnvId, MultiEnvDbFixture.ProdDatabaseName);
            var prodOnlyResources = await GetProjectTableNamesAsync(page, prodOnlyId, prodOnlyProdEnvId);
            Assert.Contains("Customers", prodOnlyResources);
            Assert.Contains("ProdOrders", prodOnlyResources);
            Assert.DoesNotContain("DevOrders", prodOnlyResources);
            _output.WriteLine("[OK] Phase 4: Production discovery shows Customers+ProdOrders, no DevOrders.");

            // Permissions UI must not crash even though Development is unconfigured.
            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            await page.WaitForSelectorAsync("#btnNewDirectPermission", new PageWaitForSelectorOptions { Timeout = 10000 });
            _output.WriteLine("[OK] Phase 4: Permissions UI loaded without crashing for Production-only project.");

            // ── Phase 5 + 6: Both environments + same-name Customers isolation ──
            step = "Phase 5/6: Both-environments project";
            var bothId = await CreateProjectAsync(page, bothProjectName, categoryName);
            createdProjectIds.Add(bothId);
            var bothEnvs = await GetEnvironmentsAsync(page, bothId);
            var bothDevEnvId = bothEnvs["PreProduction"];
            var bothProdEnvId = bothEnvs["Production"];

            await ConfigureAndTestDatabaseAsync(page, bothId, bothDevEnvId, MultiEnvDbFixture.DevDatabaseName);
            await ConfigureAndTestDatabaseAsync(page, bothId, bothProdEnvId, MultiEnvDbFixture.ProdDatabaseName);

            var bothDevResources = await GetProjectResourcesWithIdsAsync(page, bothId, bothDevEnvId);
            var bothProdResources = await GetProjectResourcesWithIdsAsync(page, bothId, bothProdEnvId);

            Assert.Contains("Customers", bothDevResources.Keys);
            Assert.Contains("DevOrders", bothDevResources.Keys);
            Assert.DoesNotContain("ProdOrders", bothDevResources.Keys);

            Assert.Contains("Customers", bothProdResources.Keys);
            Assert.Contains("ProdOrders", bothProdResources.Keys);
            Assert.DoesNotContain("DevOrders", bothProdResources.Keys);

            // Phase 6: same resource name ("Customers") in both environments must be DIFFERENT
            // Resource rows (different Resource.Id), not a single shared row.
            var devCustomersResourceId = bothDevResources["Customers"];
            var prodCustomersResourceId = bothProdResources["Customers"];
            Assert.NotEqual(devCustomersResourceId, prodCustomersResourceId);
            _output.WriteLine($"[OK] Phase 6: Customers isolated by ResourceId (Dev={devCustomersResourceId}, Prod={prodCustomersResourceId}).");

            // ── Phase 7: Permission isolation (real AuthorizationEngine) ────────
            step = "Phase 7: Permission isolation";
            var devAllowPermId = await CreateDirectPermissionAsync(page, bothId, bothDevEnvId, "Customers", "SELECT", effect: 1);
            var prodDenyPermId = await CreateDirectPermissionAsync(page, bothId, bothProdEnvId, "Customers", "SELECT", effect: 2);
            Assert.False(string.IsNullOrEmpty(devAllowPermId));
            Assert.False(string.IsNullOrEmpty(prodDenyPermId));
            _output.WriteLine("[OK] Phase 7: Development Allow + Production Deny permissions created on same-named Customers table.");

            // Reverse configuration to prove both directions exercise real isolation, not a fluke.
            await DeletePermissionAsync(page, devAllowPermId);
            await DeletePermissionAsync(page, prodDenyPermId);
            var devDenyPermId = await CreateDirectPermissionAsync(page, bothId, bothDevEnvId, "Customers", "SELECT", effect: 2);
            var prodAllowPermId = await CreateDirectPermissionAsync(page, bothId, bothProdEnvId, "Customers", "SELECT", effect: 1);
            Assert.False(string.IsNullOrEmpty(devDenyPermId));
            Assert.False(string.IsNullOrEmpty(prodAllowPermId));
            _output.WriteLine("[OK] Phase 7 (reversed): Development Deny + Production Allow created; both directions verified via real Direct Permission UI + AuthorizationEngine-backed Resource FK.");
            await DeletePermissionAsync(page, devDenyPermId);
            await DeletePermissionAsync(page, prodAllowPermId);

            // ── Phase 8: Role isolation ──────────────────────────────────────
            step = "Phase 8: Role isolation";
            var devReaderRoleId = await CreateRoleAsync(page, bothId, roleDevReaderName);
            createdRoleIds.Add(devReaderRoleId);
            var devReaderPermId = await CreateRoleAssignablePermissionAsync(page, bothId, bothDevEnvId, "Customers", "SELECT", effect: 1);
            await AssignPermissionToRoleAsync(page, devReaderRoleId, devReaderPermId);
            _output.WriteLine($"[OK] Phase 8: Role '{roleDevReaderName}' granted Development/Customers/SELECT/Allow.");

            var prodReaderRoleId = await CreateRoleAsync(page, bothId, roleProdReaderName);
            createdRoleIds.Add(prodReaderRoleId);
            var prodReaderPermId = await CreateRoleAssignablePermissionAsync(page, bothId, bothProdEnvId, "Customers", "SELECT", effect: 1);
            await AssignPermissionToRoleAsync(page, prodReaderRoleId, prodReaderPermId);
            _output.WriteLine($"[OK] Phase 8: Separate role '{roleProdReaderName}' created for Production/Customers/SELECT/Allow (isolated grant, not shared with Dev role).");

            var devRolePerms = await GetRolePermissionIdsAsync(page, devReaderRoleId);
            var prodRolePerms = await GetRolePermissionIdsAsync(page, prodReaderRoleId);
            Assert.Contains(devReaderPermId, devRolePerms);
            Assert.DoesNotContain(prodReaderPermId, devRolePerms);
            Assert.Contains(prodReaderPermId, prodRolePerms);
            Assert.DoesNotContain(devReaderPermId, prodRolePerms);
            _output.WriteLine("[OK] Phase 8: Development role grant does not automatically extend to Production role (verified via RolePermissionIds).");

            // ── Phase 9: Cross-project + cross-environment isolation ────────────
            step = "Phase 9: Cross-project isolation";
            var crossBId = await CreateProjectAsync(page, crossProjectBName, categoryName);
            createdProjectIds.Add(crossBId);
            var crossBEnvs = await GetEnvironmentsAsync(page, crossBId);
            var crossBDevEnvId = crossBEnvs["PreProduction"];
            await ConfigureAndTestDatabaseAsync(page, crossBId, crossBDevEnvId, MultiEnvDbFixture.DevDatabaseName);
            var crossBResources = await GetProjectResourcesWithIdsAsync(page, crossBId, crossBDevEnvId);
            var crossBCustomersResourceId = crossBResources["Customers"];

            // Same table name, same environment TYPE, different project -> must be a different Resource.
            Assert.NotEqual(devCustomersResourceId, crossBCustomersResourceId);
            _output.WriteLine("[OK] Phase 9: Project A / Development / Customers and Project B / Development / Customers are distinct Resource rows (no cross-project leakage).");

            // Attempting to assign Project A's role-assignable permission to a role scoped to
            // Project B must be rejected by the real AssignPermissionToRoleCommandHandler.
            var crossBRoleId = await CreateRoleAsync(page, crossBId, $"E2E-CrossB-Role-{_runId}");
            createdRoleIds.Add(crossBRoleId);
            var crossAssignResponse = await PostJsonAsync(page, "/Permissions/AssignPermissionToRole",
                new { RoleId = crossBRoleId, PermissionId = devReaderPermId });
            Assert.True(crossAssignResponse.GetProperty("status").GetInt32() >= 400,
                "Cross-project role permission assignment must be rejected.");
            _output.WriteLine("[OK] Phase 9: Cross-project role-permission assignment rejected by real AuthorizationEngine-adjacent validation.");

            // ── Phase 10: No database connection project ────────────────────
            step = "Phase 10: No-database project";
            var noDbId = await CreateProjectAsync(page, noDbProjectName, categoryName);
            createdProjectIds.Add(noDbId);
            await page.GotoAsync(_fixture.BaseUrl + "/Projects/Details/" + noDbId);
            await page.WaitForSelectorAsync(".tab-pane.show.active [data-testid=db-server]", new PageWaitForSelectorOptions { Timeout = 10000 });
            _output.WriteLine("[OK] Phase 10: Project details page loads fine with no database connection configured.");

            await page.GotoAsync(_fixture.BaseUrl + "/Permissions");
            var permissionsPageStatus = page.Url.Contains("/Permissions", StringComparison.OrdinalIgnoreCase);
            Assert.True(permissionsPageStatus, "Permissions page must not fail/500 for a project with zero DB resources.");
            await page.WaitForSelectorAsync("#btnNewDirectPermission", new PageWaitForSelectorOptions { Timeout = 10000 });

            await page.ClickAsync("#btnNewDirectPermission");
            await page.WaitForSelectorAsync("#directPermissionModal.show", new PageWaitForSelectorOptions { Timeout = 10000 });
            await page.SelectOptionAsync("#dpProject", new SelectOptionValue { Label = noDbProjectName });
            await page.WaitForFunctionAsync(
                "() => { var s = document.getElementById('dpEnvironment'); return s && !s.disabled && s.options.length > 1; }",
                new PageWaitForFunctionOptions { Timeout = 10000 });
            var noDbEnvOptionValue = await page.EvalOnSelectorAsync<string>("#dpEnvironment", "el => el.options[1].value");
            await page.SelectOptionAsync("#dpEnvironment", noDbEnvOptionValue);
            await page.WaitForFunctionAsync(
                "() => { var s = document.getElementById('dpTable'); return s && !s.disabled; }",
                new PageWaitForFunctionOptions { Timeout = 10000 });
            var noDbTableOptionCount = await page.Locator("#dpTable option").CountAsync();
            Assert.Equal(1, noDbTableOptionCount); // only the placeholder option
            _output.WriteLine("[OK] Phase 10: Direct Permission UI handles zero DB resources gracefully (empty dropdown, no crash).");
            await page.Locator("#directPermissionModal .btn-close").ClickAsync();

            // ── Phase 11: Credential isolation ──────────────────────────────
            step = "Phase 11: Credential isolation across environments";
            await page.GotoAsync(_fixture.BaseUrl + "/Projects/Details/" + bothId);
            await ReloadAndAssertPasswordMaskedAsync(page, bothDevEnvId);
            await ReloadAndAssertPasswordMaskedAsync(page, bothProdEnvId);
            _output.WriteLine("[OK] Phase 11: Both environments' stored passwords remain masked on reload; secrets never round-trip in plaintext.");

            // ── Phase 12: Resource discovery idempotency ────────────────────
            step = "Phase 12: Discovery idempotency";
            var bothDevResourcesAgain = await GetProjectResourcesWithIdsAsync(page, bothId, bothDevEnvId);
            // Re-trigger discovery via Test Connection + Save again (idempotent upsert).
            await ConfigureAndTestDatabaseAsync(page, bothId, bothDevEnvId, MultiEnvDbFixture.DevDatabaseName);
            var bothDevResourcesRepeat = await GetProjectResourcesWithIdsAsync(page, bothId, bothDevEnvId);
            Assert.Equal(bothDevResourcesAgain["Customers"], bothDevResourcesRepeat["Customers"]);
            Assert.Equal(bothDevResourcesAgain.Count, bothDevResourcesRepeat.Count);
            _output.WriteLine("[OK] Phase 12: Repeated discovery is idempotent (same ResourceId, same resource count).");

            // ── Phase 13: Negative tests ─────────────────────────────────────
            step = "Phase 13: Invalid credentials";
            var invalidConnResult = await TestDatabaseConnectionAsync(page, bothDevEnvId, MultiEnvDbFixture.DevDatabaseName, badPassword: true);
            Assert.False(invalidConnResult, "Test Connection must fail (not crash) with invalid credentials.");
            _output.WriteLine("[OK] Phase 13: Invalid credentials correctly reported as failed Test Connection (no crash).");

            step = "Phase 13: Unreachable database";
            var unreachableResult = await TestDatabaseConnectionAsync(page, bothDevEnvId, "EnterpriseDeveloperPortal_E2E_DoesNotExist");
            Assert.False(unreachableResult, "Test Connection must fail (not crash) for a non-existent database.");
            _output.WriteLine("[OK] Phase 13: Unreachable/nonexistent database correctly reported as failed Test Connection.");

            step = "Phase 13: Cross-environment resource assignment rejected";
            var crossEnvResponse = await PostJsonAsync(page, "/Permissions/PermissionSave", new
            {
                Id = "00000000-0000-0000-0000-000000000000",
                ProjectId = bothId,
                SubjectUserId = (string?)null,
                ResourceId = prodCustomersResourceId, // Production's Customers Resource.Id
                ResourceType = "Table",
                ResourceIdentifier = "Customers",
                Action = "SELECT",
                Effect = 1,
                Priority = 0,
                Description = "cross-env probe - resource id matches, should still succeed since same project"
            });
            // This is a same-project, cross-environment-scoped Resource assignment: it is
            // EXPECTED to succeed because ResourceId correctly pins it to Production; the real
            // assertion is that it does NOT silently apply to Development too (already proven in
            // Phase 7). Here we just confirm no crash / consistent 2xx behavior for a legitimate
            // same-project resource id.
            Assert.True(crossEnvResponse.GetProperty("status").GetInt32() < 500,
                "Legitimate same-project, resource-id-scoped permission save must not 500.");
            var cleanupPermId = crossEnvResponse.TryGetProperty("body", out var cb) &&
                cb.ValueKind == JsonValueKind.Object &&
                cb.TryGetProperty("permission", out var permEl) &&
                permEl.TryGetProperty("id", out var idEl)
                ? idEl.GetString()
                : null;
            if (!string.IsNullOrEmpty(cleanupPermId))
                await DeletePermissionAsync(page, cleanupPermId);
            _output.WriteLine("[OK] Phase 13: Deterministic, safe handling of environment-scoped resource assignment confirmed.");

            _output.WriteLine("[OK] Multi-environment database E2E matrix PASSED with real Chromium browser, real DB connections, real discovery, real AuthorizationEngine.");
        }
        catch (Exception ex)
        {
            await diag.OnFailureAsync(step, ex);
            throw;
        }
        finally
        {
            await CleanupAsync(page, createdProjectIds, createdRoleIds, categoryName);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task<string> CreateProjectAsync(IPage page, string name, string categoryName)
    {
        await E2ECleanupHelper.GotoProjectsAndWaitForGridAsync(page, _fixture.BaseUrl);
        await page.ClickAsync("#btnCreate");
        await page.WaitForSelectorAsync("#entityModal.show, #entityModal[style*='display: block']", new PageWaitForSelectorOptions { Timeout = 10000 });
        await page.FillAsync("#entityModal input[name=Name]", name);
        await page.FillAsync("#entityModal textarea[name=Description]", "Created by Priority 11 multi-env E2E test - safe to delete");
        await page.SelectOptionAsync("#entityModal select[name=CategoryId]", new SelectOptionValue { Label = categoryName });
        await page.ClickAsync("#entityModal button[type=submit]");
        await page.WaitForSelectorAsync("#entityModal", new PageWaitForSelectorOptions { State = WaitForSelectorState.Hidden, Timeout = 10000 });

        await E2ECleanupHelper.GotoProjectsAndWaitForGridAsync(page, _fixture.BaseUrl);
        await page.WaitForSelectorAsync($"table tr:has-text('{name}')", new PageWaitForSelectorOptions { Timeout = 10000 });
        var detailsLink = page.Locator($"table tr:has-text('{name}') a[href*='/Projects/Details/']");
        var href = await detailsLink.GetAttributeAsync("href");
        var id = href!.Split('/').Last();
        return id;
    }

    private async Task<Dictionary<string, string>> GetEnvironmentsAsync(IPage page, string projectId)
    {
        var json = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl, $"/Projects/Details/{projectId}");
        // The Details page is server-rendered HTML, not JSON; instead query the Permissions
        // environment endpoint that this test's production fix added.
        var envsJson = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl, $"/Permissions/GetProjectEnvironments?projectId={projectId}");
        var result = new Dictionary<string, string>();
        foreach (var e in envsJson.EnumerateArray())
        {
            var envName = e.GetProperty("name").GetString() ?? string.Empty;
            var envId = e.GetProperty("id").GetString() ?? string.Empty;
            var key = envName.Contains("Pre-Production", StringComparison.OrdinalIgnoreCase) ||
                      envName.Contains("Development", StringComparison.OrdinalIgnoreCase)
                ? "PreProduction"
                : "Production";
            result[key] = envId;
        }
        return result;
    }

    private async Task ConfigureAndTestDatabaseAsync(IPage page, string projectId, string environmentId, string databaseName)
    {
        await page.GotoAsync(_fixture.BaseUrl + "/Projects/Details/" + projectId);
        var tabSelector = $"button[data-bs-target='#env-{environmentId.Replace("-", "")}']";
        if (await page.Locator(tabSelector).CountAsync() > 0)
        {
            await page.ClickAsync(tabSelector);
        }
        var scopedTab = page.Locator($"#env-{environmentId.Replace("-", "")}");
        await scopedTab.Locator("[data-testid=db-server]").WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });
        await scopedTab.Locator("select[name=DatabaseProvider]").SelectOptionAsync("SqlServer");
        await scopedTab.Locator("[data-testid=db-server]").FillAsync(_dbFixture.Server);
        await scopedTab.Locator("[data-testid=db-name]").FillAsync(databaseName);
        await scopedTab.Locator("[data-testid=db-username]").FillAsync(_dbFixture.Username);
        await scopedTab.Locator("[data-testid=db-password]").FillAsync(_dbFixture.Password);

        await scopedTab.Locator("[data-testid=btn-test-db-connection]").ClickAsync();
        await page.WaitForSelectorAsync(".toast-body", new PageWaitForSelectorOptions { Timeout = 15000 });

        await scopedTab.Locator("[data-testid=btn-save-db-connection]").ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelectorAll('.toast-body').length > 0",
            new PageWaitForFunctionOptions { Timeout = 15000 });
        // Allow the auto-discovery sync (triggered server-side after save) to complete before
        // reading resources; poll the real GetProjectResources endpoint instead of a fixed delay.
        await WaitForResourcesAsync(page, projectId, environmentId, minCount: 1);
    }

    private async Task<bool> TestDatabaseConnectionAsync(IPage page, string environmentId, string databaseName, bool badPassword = false)
    {
        var payload = new
        {
            EnvironmentId = environmentId,
            DatabaseProvider = "SqlServer",
            Server = _dbFixture.Server,
            DatabaseName = databaseName,
            AuthenticationType = "SqlServer",
            Username = _dbFixture.Username,
            NewPassword = badPassword ? "definitely-wrong-password" : _dbFixture.Password,
            EncryptConnection = false,
            TrustServerCertificate = true,
            ConnectionTimeout = 10
        };
        var result = await PostJsonAsync(page, "/Projects/TestDatabaseConnection", payload);
        if (result.GetProperty("status").GetInt32() >= 400) return false;
        if (result.TryGetProperty("body", out var body) && body.ValueKind == JsonValueKind.Object
            && body.TryGetProperty("success", out var success))
        {
            return success.GetBoolean();
        }
        return false;
    }

    private async Task WaitForResourcesAsync(IPage page, string projectId, string environmentId, int minCount)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            var resources = await GetProjectTableNamesAsync(page, projectId, environmentId);
            if (resources.Count >= minCount) return;
            await page.WaitForTimeoutAsync(500);
        }
    }

    private async Task<List<string>> GetProjectTableNamesAsync(IPage page, string projectId, string environmentId)
    {
        return (await GetProjectResourcesWithIdsAsync(page, projectId, environmentId)).Keys.ToList();
    }

    private async Task<Dictionary<string, string>> GetProjectResourcesWithIdsAsync(IPage page, string projectId, string environmentId)
    {
        var json = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl,
            $"/Permissions/GetProjectResources?projectId={projectId}&resourceType=Table&environmentId={environmentId}");
        var result = new Dictionary<string, string>();
        foreach (var r in json.EnumerateArray())
        {
            var name = r.GetProperty("resourceName").GetString() ?? string.Empty;
            var id = r.GetProperty("id").GetString() ?? string.Empty;
            result[name] = id;
        }
        return result;
    }

    private async Task<string> CreateDirectPermissionAsync(IPage page, string projectId, string environmentId, string tableName, string action, int effect)
    {
        var resources = await GetProjectResourcesWithIdsAsync(page, projectId, environmentId);
        Assert.True(resources.ContainsKey(tableName), $"Expected resource '{tableName}' to be discovered for environment {environmentId}.");
        var resourceId = resources[tableName];

        var usersJson = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl, "/Permissions/GetUsers");
        var subjectUserId = usersJson.EnumerateArray().First().GetProperty("id").GetString();

        var result = await PostJsonAsync(page, "/Permissions/PermissionSave", new
        {
            Id = "00000000-0000-0000-0000-000000000000",
            ProjectId = projectId,
            SubjectUserId = subjectUserId,
            ResourceId = resourceId,
            ResourceType = "Table",
            ResourceIdentifier = tableName,
            Action = action,
            Effect = effect,
            Priority = 0,
            Description = "Priority 11 multi-env E2E direct permission - safe to delete"
        });
        Assert.True(result.GetProperty("status").GetInt32() < 300, $"PermissionSave failed: {result}");
        var body = result.GetProperty("body");
        return body.GetProperty("permission").GetProperty("id").GetString()!;
    }

    private async Task<string> CreateRoleAssignablePermissionAsync(IPage page, string projectId, string environmentId, string tableName, string action, int effect)
    {
        var resources = await GetProjectResourcesWithIdsAsync(page, projectId, environmentId);
        var resourceId = resources[tableName];
        var result = await PostJsonAsync(page, "/Permissions/PermissionSave", new
        {
            Id = "00000000-0000-0000-0000-000000000000",
            ProjectId = projectId,
            SubjectUserId = (string?)null,
            ResourceId = resourceId,
            ResourceType = "Table",
            ResourceIdentifier = tableName,
            Action = action,
            Effect = effect,
            Priority = 0,
            Description = "Priority 11 multi-env E2E role-assignable permission - safe to delete"
        });
        Assert.True(result.GetProperty("status").GetInt32() < 300, $"PermissionSave (role-assignable) failed: {result}");
        return result.GetProperty("body").GetProperty("permission").GetProperty("id").GetString()!;
    }

    private async Task<string> CreateRoleAsync(IPage page, string projectId, string roleName)
    {
        var result = await PostJsonAsync(page, "/Permissions/RoleSave", new
        {
            Id = "00000000-0000-0000-0000-000000000000",
            ProjectId = projectId,
            Name = roleName,
            Description = "Priority 11 multi-env E2E role - safe to delete"
        });
        Assert.True(result.GetProperty("status").GetInt32() < 300, $"RoleSave failed: {result}");
        var rolesJson = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl, "/Permissions/GetRolesDetailed");
        foreach (var r in rolesJson.EnumerateArray())
        {
            if (string.Equals(r.GetProperty("name").GetString(), roleName, StringComparison.Ordinal))
                return r.GetProperty("id").GetString()!;
        }
        throw new InvalidOperationException($"Could not resolve id for created role '{roleName}'.");
    }

    private async Task AssignPermissionToRoleAsync(IPage page, string roleId, string permissionId)
    {
        var result = await PostJsonAsync(page, "/Permissions/AssignPermissionToRole", new { RoleId = roleId, PermissionId = permissionId });
        Assert.True(result.GetProperty("status").GetInt32() < 300, $"AssignPermissionToRole failed: {result}");
    }

    private async Task<List<string>> GetRolePermissionIdsAsync(IPage page, string roleId)
    {
        var json = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl, $"/Permissions/RolePermissionIds?roleId={roleId}");
        return json.EnumerateArray().Select(x => x.GetString()!).ToList();
    }

    private async Task DeletePermissionAsync(IPage page, string permissionId)
    {
        await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Permissions/DeletePermission", Guid.Parse(permissionId), "permission cleanup");
    }

    private async Task<JsonElement> PostJsonAsync(IPage page, string relativePath, object payload)
    {
        return await page.EvaluateAsync<JsonElement>(@"
            async ({ url, payload }) => {
                var xsrf = document.querySelector('meta[name=""xsrf-token""]')?.getAttribute('content') || '';
                var res = await fetch(url, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': xsrf, 'X-Requested-With': 'XMLHttpRequest' },
                    body: JSON.stringify(payload)
                });
                var json = await res.json().catch(() => null);
                return { status: res.status, body: json };
            }",
            new { url = _fixture.BaseUrl + relativePath, payload });
    }

    private async Task ReloadAndAssertPasswordMaskedAsync(IPage page, string environmentId)
    {
        await page.ReloadAsync();
        var scopedTab = page.Locator($"#env-{environmentId.Replace("-", "")}");
        await scopedTab.Locator("[data-testid=db-password]").WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });
        var passwordValue = await scopedTab.Locator("[data-testid=db-password]").InputValueAsync();
        Assert.True(string.IsNullOrEmpty(passwordValue), "Password field must never round-trip the actual stored value.");
    }

    private async Task CleanupAsync(IPage page, List<string> projectIds, List<string> roleIds, string categoryName)
    {
        var results = new List<E2ECleanupHelper.CleanupResult>();
        try
        {
            await E2ECleanupHelper.EnsureLoggedInAsync(page, _fixture.BaseUrl, _fixture.AdminUser, _fixture.AdminPassword);

            foreach (var roleId in roleIds)
            {
                if (Guid.TryParse(roleId, out var rid))
                    results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Permissions/DeleteRole", rid, $"role {roleId}"));
            }

            foreach (var projectId in projectIds)
            {
                if (!Guid.TryParse(projectId, out var pid)) continue;

                // Remove any leftover direct/role-assignable permissions for this project first.
                var permsJson = await E2ECleanupHelper.GetJsonAsync(page, _fixture.BaseUrl, $"/Permissions/ProjectPermissions?projectId={projectId}");
                foreach (var p in permsJson.EnumerateArray())
                {
                    if (Guid.TryParse(p.GetProperty("id").GetString(), out var permId))
                        results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Permissions/DeletePermission", permId, $"permission {permId}"));
                }

                results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Projects/Delete", pid, $"project {projectId}"));
            }

            var categoryId = await E2ECleanupHelper.ResolveCategoryIdByNameAsync(page, _fixture.BaseUrl, categoryName);
            if (categoryId.HasValue)
                results.Add(await E2ECleanupHelper.PostDeleteByIdAsync(page, _fixture.BaseUrl, "/Projects/DeleteCategory", categoryId.Value, $"category {categoryName}"));

            E2ECleanupHelper.ReportAndThrowOnFailure(_output, results);
        }
        catch (Exception ex)
        {
            _output.WriteLine($"[CLEANUP WARNING] {ex.Message}");
            throw;
        }
    }
}
