using Microsoft.Playwright;
using Xunit.Abstractions;

namespace EnterpriseDeveloperPortal.E2E.Diagnostics;

/// <summary>
/// Attaches console/network diagnostics to a Playwright page and captures screenshots + traces
/// on failure. Never logs request/response bodies (so DB passwords/secrets typed into forms are
/// never printed), only URLs, HTTP methods, and status codes.
/// </summary>
public sealed class DiagnosticsCollector : IAsyncDisposable
{
    private readonly IPage _page;
    private readonly IBrowserContext _context;
    private readonly ITestOutputHelper _output;
    private readonly string _artifactsDir;
    private readonly List<string> _consoleErrors = new();
    private readonly List<string> _failedRequests = new();
    private bool _tracingStarted;

    public DiagnosticsCollector(IPage page, IBrowserContext context, ITestOutputHelper output, string testName)
    {
        _page = page;
        _context = context;
        _output = output;
        _artifactsDir = Path.Combine(AppContext.BaseDirectory, "e2e-artifacts", testName);
        Directory.CreateDirectory(_artifactsDir);

        _page.Console += (_, msg) =>
        {
            if (msg.Type == "error")
            {
                _consoleErrors.Add(msg.Text);
            }
        };

        _page.RequestFailed += (_, req) =>
        {
            _failedRequests.Add($"{req.Method} {req.Url} -> {req.Failure}");
        };

        _page.Response += (_, resp) =>
        {
            if ((int)resp.Status >= 400)
            {
                _failedRequests.Add($"{resp.Request.Method} {resp.Url} -> HTTP {resp.Status}");
            }
        };
    }

    public async Task StartTracingAsync()
    {
        await _context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });
        _tracingStarted = true;
    }

    /// <summary>Call from a catch block (or test teardown when the test failed) to capture artifacts.</summary>
    public async Task OnFailureAsync(string stepName, Exception ex)
    {
        _output.WriteLine($"[FAILURE] Step: {stepName}");
        _output.WriteLine($"[FAILURE] Current URL: {SafeUrl()}");
        _output.WriteLine($"[FAILURE] Exception: {ex.Message}");

        var screenshotPath = Path.Combine(_artifactsDir, $"FAILURE_{Sanitize(stepName)}.png");
        try
        {
            await _page.ScreenshotAsync(new PageScreenshotOptions { Path = screenshotPath, FullPage = true });
            _output.WriteLine($"[FAILURE] Screenshot saved: {screenshotPath}");
        }
        catch (Exception screenshotEx)
        {
            _output.WriteLine($"[FAILURE] Could not capture screenshot: {screenshotEx.Message}");
        }

        if (_tracingStarted)
        {
            var tracePath = Path.Combine(_artifactsDir, $"trace_{Sanitize(stepName)}.zip");
            try
            {
                await _context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath });
                _tracingStarted = false;
                _output.WriteLine($"[FAILURE] Trace saved: {tracePath}");
            }
            catch (Exception traceEx)
            {
                _output.WriteLine($"[FAILURE] Could not save trace: {traceEx.Message}");
            }
        }

        if (_consoleErrors.Count > 0)
        {
            _output.WriteLine("[FAILURE] Console errors:");
            foreach (var e in _consoleErrors) _output.WriteLine("  " + e);
        }

        if (_failedRequests.Count > 0)
        {
            _output.WriteLine("[FAILURE] Failed/error network requests:");
            foreach (var r in _failedRequests) _output.WriteLine("  " + r);
        }
    }

    private string SafeUrl()
    {
        try { return _page.Url; } catch { return "(unavailable)"; }
    }

    private static string Sanitize(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return name.Replace(' ', '_');
    }

    public async ValueTask DisposeAsync()
    {
        if (_tracingStarted)
        {
            try { await _context.Tracing.StopAsync(); } catch { /* ignore */ }
        }
        await Task.CompletedTask;
    }
}
