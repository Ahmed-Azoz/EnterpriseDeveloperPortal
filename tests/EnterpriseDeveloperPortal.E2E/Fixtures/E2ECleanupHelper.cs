using System.Text.Json;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace EnterpriseDeveloperPortal.E2E.Fixtures;

/// <summary>
/// Shared, fail-loud E2E cleanup helper. All Priority 10 Playwright tests create real data
/// (categories, projects, roles, permissions, role-permission links, user-role links) through
/// the real UI/API. This helper removes that data through the *real* application POST endpoints
/// (never GET navigation, since delete actions are POST-only and antiforgery-protected), using the
/// same fetch + X-XSRF-TOKEN pattern the app's own admin UI uses.
///
/// This class performs no production behavior changes: it only drives existing, real endpoints
/// exactly as an authenticated admin browser session would, and it does not swallow failures —
/// any non-2xx response is recorded and surfaced so a broken cleanup step is visible instead of
/// silently leaving E2E data behind.
/// </summary>
public static class E2ECleanupHelper
{
    /// <summary>
    /// Navigates to /Projects and waits for the underlying DataTable's async
    /// <c>/Projects/ListData</c> AJAX call to complete before returning. <c>Page.GotoAsync</c>
    /// only waits for the "load" event, but the projects grid is populated by a *second*,
    /// client-side AJAX request that fires after DOMContentLoaded; without waiting for it,
    /// row-lookup locators (e.g. by project name) race against an empty/loading grid and can
    /// time out even though the project was created successfully server-side.
    /// </summary>
    public static async Task GotoProjectsAndWaitForGridAsync(IPage page, string baseUrl)
    {
        var responseTask = page.WaitForResponseAsync(r =>
            r.Url.Contains("/Projects/ListData", StringComparison.OrdinalIgnoreCase) && r.Ok);
        await page.GotoAsync(baseUrl + "/Projects");
        await responseTask;
    }

    public sealed record CleanupResult(string Description, string Endpoint, bool Success, int StatusCode, string? ResponseBody);

    /// <summary>
    /// Posts to a delete-style endpoint that accepts a single "id" via query string (e.g.
    /// <c>/Projects/Delete</c>, <c>/Projects/DeleteCategory</c>, <c>/Permissions/DeleteRole</c>,
    /// <c>/Permissions/DeletePermission</c>) with no request body, exactly like the app's own
    /// admin-fetch delete buttons.
    /// </summary>
    public static async Task<CleanupResult> PostDeleteByIdAsync(IPage page, string baseUrl, string relativePath, Guid id, string description)
    {
        var url = relativePath + "?id=" + id;
        var result = await page.EvaluateAsync<JsonElement>(@"
            async ({ url }) => {
                var xsrf = document.querySelector('meta[name=""xsrf-token""]')?.getAttribute('content') || '';
                var res = await fetch(url, {
                    method: 'POST',
                    headers: { 'X-XSRF-TOKEN': xsrf }
                });
                var text = await res.text().catch(() => '');
                return { status: res.status, ok: res.ok, body: text };
            }",
            new { url = baseUrl + url });

        var ok = result.GetProperty("ok").GetBoolean();
        var status = result.GetProperty("status").GetInt32();
        var body = result.TryGetProperty("body", out var b) ? b.GetString() : null;
        return new CleanupResult(description, url, ok, status, body);
    }

    /// <summary>
    /// Posts a JSON body to an unassign-style endpoint (e.g. <c>/Permissions/RemovePermissionFromRole</c>,
    /// <c>/Permissions/RemovePermissionFromUser</c>, <c>/Permissions/RemoveUserRole</c>).
    /// </summary>
    public static async Task<CleanupResult> PostJsonAsync(IPage page, string baseUrl, string relativePath, object payload, string description)
    {
        var result = await page.EvaluateAsync<JsonElement>(@"
            async ({ url, payload }) => {
                var xsrf = document.querySelector('meta[name=""xsrf-token""]')?.getAttribute('content') || '';
                var res = await fetch(url, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN': xsrf, 'X-Requested-With': 'XMLHttpRequest' },
                    body: JSON.stringify(payload)
                });
                var text = await res.text().catch(() => '');
                return { status: res.status, ok: res.ok, body: text };
            }",
            new { url = baseUrl + relativePath, payload });

        var ok = result.GetProperty("ok").GetBoolean();
        var status = result.GetProperty("status").GetInt32();
        var body = result.TryGetProperty("body", out var b) ? b.GetString() : null;
        return new CleanupResult(description, relativePath, ok, status, body);
    }

    /// <summary>Performs a same-origin authenticated GET and parses the JSON response.</summary>
    public static async Task<JsonElement> GetJsonAsync(IPage page, string baseUrl, string relativePath)
    {
        return await page.EvaluateAsync<JsonElement>(@"
            async ({ url }) => {
                var res = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
                return await res.json();
            }",
            new { url = baseUrl + relativePath });
    }

    /// <summary>
    /// Resolves a Category's id from its display name by fetching the real <c>/Projects/Create</c>
    /// partial view (the same markup the "New Project" modal injects), which renders the live,
    /// non-deleted category list as &lt;option&gt; elements. This avoids relying on any modal
    /// actually being opened in the DOM.
    /// </summary>
    public static async Task<Guid?> ResolveCategoryIdByNameAsync(IPage page, string baseUrl, string categoryName)
    {
        var idString = await page.EvaluateAsync<string?>(@"
            async ({ url, name }) => {
                var res = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
                var html = await res.text();
                var doc = new DOMParser().parseFromString(html, 'text/html');
                var opt = Array.from(doc.querySelectorAll('select[name=CategoryId] option')).find(o => o.textContent.trim() === name);
                return opt ? opt.getAttribute('value') : null;
            }",
            new { url = baseUrl + "/Projects/Create", name = categoryName });
        return string.IsNullOrEmpty(idString) ? null : Guid.Parse(idString);
    }

    /// <summary>
    /// Ensures the page session is authenticated as admin before cleanup runs (tests may end on
    /// the Login page after a logout step or a failure mid-flow).
    /// </summary>
    public static async Task EnsureLoggedInAsync(IPage page, string baseUrl, string adminUser, string adminPassword)
    {
        if (page.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase))
        {
            await page.FillAsync("#UserName", adminUser);
            await page.FillAsync("#Password", adminPassword);
            await page.ClickAsync("button[type=submit]");
            await page.WaitForURLAsync(url => !url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 10000 });
        }
        else
        {
            // Navigate to a known authenticated page to guarantee the antiforgery meta tag is present.
            await page.GotoAsync(baseUrl + "/Projects");
            if (page.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase))
            {
                await page.FillAsync("#UserName", adminUser);
                await page.FillAsync("#Password", adminPassword);
                await page.ClickAsync("button[type=submit]");
                await page.WaitForURLAsync(url => !url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase), new PageWaitForURLOptions { Timeout = 10000 });
            }
        }
    }

    /// <summary>
    /// Writes each cleanup result to the test output and throws an <see cref="Exception"/>
    /// listing every failed step if any occurred, so cleanup defects are never silently swallowed.
    /// </summary>
    public static void ReportAndThrowOnFailure(ITestOutputHelper output, IReadOnlyList<CleanupResult> results)
    {
        var failures = new List<string>();
        foreach (var r in results)
        {
            if (r.Success)
            {
                output.WriteLine($"[CLEANUP OK] {r.Description} -> POST {r.Endpoint} ({r.StatusCode})");
            }
            else
            {
                var msg = $"[CLEANUP FAIL] {r.Description} -> POST {r.Endpoint} returned {r.StatusCode}. Body: {r.ResponseBody}";
                output.WriteLine(msg);
                failures.Add(msg);
            }
        }

        if (failures.Count > 0)
        {
            throw new InvalidOperationException(
                "E2E cleanup failed for one or more entities:\n" + string.Join("\n", failures));
        }
    }
}
