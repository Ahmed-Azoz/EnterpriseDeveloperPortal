using System.Diagnostics;
using System.Net.Http;
using Microsoft.Playwright;
using Xunit;

namespace EnterpriseDeveloperPortal.E2E.Fixtures;

/// <summary>
/// Starts the real EnterpriseDeveloperPortal.Web application as a child process (via `dotnet run`)
/// against the Development configuration, waits for it to become reachable, and provides a
/// Playwright Chromium browser instance for tests to drive against the live app.
///
/// The application is NOT mocked or replaced: this fixture launches the actual ASP.NET Core
/// process and tests interact with it purely through the browser, exactly like a real user.
///
/// Configuration (environment variables, all optional):
///   E2E_BASE_URL            - base URL of the running app (default: http://localhost:61936)
///   E2E_SKIP_APP_START      - if "true", assumes the app is already running and this fixture
///                             will only wait for it to respond instead of launching a process.
///   E2E_ADMIN_USER          - admin username used to sign in (default: admin)
///   E2E_ADMIN_PASSWORD      - admin password used to sign in (no default; must be supplied,
///                             either via this variable or via the app's own seeded dev admin).
///   E2E_HEADLESS            - "false" to run browser headed for local debugging (default: true)
///
/// See tests/EnterpriseDeveloperPortal.E2E/README.md for full setup/cleanup documentation.
/// </summary>
public sealed class WebAppFixture : IAsyncLifetime
{
    private Process? _appProcess;
    private Process? _testApiProcess;
    private IPlaywright? _playwright;

    public string BaseUrl { get; } = Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:61936";

    public string AdminUser { get; } = Environment.GetEnvironmentVariable("E2E_ADMIN_USER") ?? "admin";

    public string AdminPassword { get; } = Environment.GetEnvironmentVariable("E2E_ADMIN_PASSWORD") ?? "Admin@123";

    /// <summary>
    /// Base URL of the deterministic EnterpriseDeveloperPortal.TestApi fixture used to exercise
    /// API connection, discovery, and authorization E2E scenarios without depending on any
    /// external/public API.
    /// </summary>
    public string TestApiBaseUrl { get; } = Environment.GetEnvironmentVariable("E2E_TEST_API_BASE_URL") ?? "http://localhost:61937";

    public bool Headless { get; } =
        !string.Equals(Environment.GetEnvironmentVariable("E2E_HEADLESS"), "false", StringComparison.OrdinalIgnoreCase);

    public IBrowser Browser { get; private set; } = null!;

    public bool AppStartedByFixture { get; private set; }

    public bool TestApiStartedByFixture { get; private set; }

    public async Task InitializeAsync()
    {
        var skipStart = string.Equals(Environment.GetEnvironmentVariable("E2E_SKIP_APP_START"), "true", StringComparison.OrdinalIgnoreCase);

        if (!skipStart)
        {
            await StartWebAppAsync();
            await StartTestApiAsync();
        }

        await WaitForAppReadyAsync();
        await WaitForTestApiReadyAsync();

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = Headless
        });
    }

    private async Task StartTestApiAsync()
    {
        var repoRoot = FindRepoRoot();
        var testApiProjectPath = Path.Combine(repoRoot, "tests", "EnterpriseDeveloperPortal.TestApi", "EnterpriseDeveloperPortal.TestApi.csproj");

        if (!File.Exists(testApiProjectPath))
        {
            throw new InvalidOperationException(
                $"Could not locate the Test API project at '{testApiProjectPath}'. Set E2E_SKIP_APP_START=true and start " +
                "EnterpriseDeveloperPortal.TestApi manually before running the E2E tests.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --no-build --project \"{testApiProjectPath}\" --urls \"{TestApiBaseUrl}\"",
            WorkingDirectory = Path.GetDirectoryName(testApiProjectPath),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.EnvironmentVariables["ASPNETCORE_ENVIRONMENT"] = "Development";

        _testApiProcess = Process.Start(startInfo);
        if (_testApiProcess is null)
        {
            throw new InvalidOperationException("Failed to start the EnterpriseDeveloperPortal.TestApi process.");
        }

        TestApiStartedByFixture = true;

        _ = Task.Run(async () =>
        {
            try
            {
                while (!_testApiProcess.StandardOutput.EndOfStream)
                {
                    await _testApiProcess.StandardOutput.ReadLineAsync();
                }
            }
            catch { /* process exited */ }
        });
        _ = Task.Run(async () =>
        {
            try
            {
                while (!_testApiProcess.StandardError.EndOfStream)
                {
                    await _testApiProcess.StandardError.ReadLineAsync();
                }
            }
            catch { /* process exited */ }
        });

        await Task.CompletedTask;
    }

    private async Task WaitForTestApiReadyAsync()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow.AddSeconds(60);
        Exception? lastError = null;

        while (DateTime.UtcNow < deadline)
        {
            if (_testApiProcess is { HasExited: true })
            {
                throw new InvalidOperationException(
                    $"EnterpriseDeveloperPortal.TestApi process exited early with code {_testApiProcess.ExitCode}.");
            }

            try
            {
                var response = await client.GetAsync(TestApiBaseUrl + "/health");
                if ((int)response.StatusCode < 500)
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                lastError = ex;
            }

            await Task.Delay(1000);
        }

        throw new InvalidOperationException(
            $"Timed out waiting for EnterpriseDeveloperPortal.TestApi to become reachable at {TestApiBaseUrl}. " +
            $"Last error: {lastError?.Message}. " +
            "Ensure the project builds and can start, or start it manually and set E2E_SKIP_APP_START=true.");
    }

    private async Task StartWebAppAsync()
    {
        var repoRoot = FindRepoRoot();
        var webProjectPath = Path.Combine(repoRoot, "src", "EnterpriseDeveloperPortal.Web", "EnterpriseDeveloperPortal.Web.csproj");

        if (!File.Exists(webProjectPath))
        {
            throw new InvalidOperationException(
                $"Could not locate the Web project at '{webProjectPath}'. Set E2E_SKIP_APP_START=true and start " +
                "EnterpriseDeveloperPortal.Web manually before running the E2E tests.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --no-build --project \"{webProjectPath}\" --urls \"{BaseUrl}\"",
            WorkingDirectory = Path.GetDirectoryName(webProjectPath),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.EnvironmentVariables["ASPNETCORE_ENVIRONMENT"] = "Development";

        _appProcess = Process.Start(startInfo);
        if (_appProcess is null)
        {
            throw new InvalidOperationException("Failed to start the EnterpriseDeveloperPortal.Web process.");
        }

        AppStartedByFixture = true;

        // Drain output asynchronously so the child process never blocks on a full stdout/stderr pipe.
        _ = Task.Run(async () =>
        {
            try
            {
                while (!_appProcess.StandardOutput.EndOfStream)
                {
                    await _appProcess.StandardOutput.ReadLineAsync();
                }
            }
            catch { /* process exited */ }
        });
        _ = Task.Run(async () =>
        {
            try
            {
                while (!_appProcess.StandardError.EndOfStream)
                {
                    await _appProcess.StandardError.ReadLineAsync();
                }
            }
            catch { /* process exited */ }
        });
    }

    private async Task WaitForAppReadyAsync()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow.AddSeconds(90);
        Exception? lastError = null;

        while (DateTime.UtcNow < deadline)
        {
            if (_appProcess is { HasExited: true })
            {
                throw new InvalidOperationException(
                    $"EnterpriseDeveloperPortal.Web process exited early with code {_appProcess.ExitCode}. " +
                    "Check that the dev database/connection string is configured (see appsettings.Development.json).");
            }

            try
            {
                var response = await client.GetAsync(BaseUrl + "/Account/Login");
                if ((int)response.StatusCode < 500)
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                lastError = ex;
            }

            await Task.Delay(1000);
        }

        throw new InvalidOperationException(
            $"Timed out waiting for EnterpriseDeveloperPortal.Web to become reachable at {BaseUrl}. " +
            $"Last error: {lastError?.Message}. " +
            "Ensure the app can start (dev DB reachable, appsettings.Development.json present), or start it manually and set E2E_SKIP_APP_START=true.");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EnterpriseDeveloperPortal.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName
            ?? throw new InvalidOperationException("Could not locate EnterpriseDeveloperPortal.sln above the test output directory.");
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.CloseAsync();
        }
        _playwright?.Dispose();

        if (_appProcess is { HasExited: false })
        {
            try
            {
                _appProcess.Kill(entireProcessTree: true);
                _appProcess.WaitForExit(5000);
            }
            catch { /* best-effort shutdown */ }
        }
        _appProcess?.Dispose();

        if (_testApiProcess is { HasExited: false })
        {
            try
            {
                _testApiProcess.Kill(entireProcessTree: true);
                _testApiProcess.WaitForExit(5000);
            }
            catch { /* best-effort shutdown */ }
        }
        _testApiProcess?.Dispose();
    }
}

[CollectionDefinition(Name)]
public sealed class WebAppCollection : ICollectionFixture<WebAppFixture>
{
    public const string Name = "WebApp collection";
}
