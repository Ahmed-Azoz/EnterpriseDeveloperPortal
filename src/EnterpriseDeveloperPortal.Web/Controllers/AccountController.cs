using System.Security.Claims;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Handles user authentication (login / logout) and self-service registration.
/// All database operations are wrapped in try/catch blocks so that an unavailable
/// SQL Server produces a clear, user-friendly message rather than an unhandled 500.
/// </summary>
public class AccountController : Controller
{
    private readonly ApplicationDbContext          _db;
    private readonly ILogger<AccountController>   _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public AccountController(
        ApplicationDbContext        db,
        ILogger<AccountController> logger)
    {
        _db     = db;
        _logger = logger;
    }

    // ── Login ─────────────────────────────────────────────────────────────────

    /// <summary>Renders the login form.</summary>
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    /// <summary>
    /// Processes login form submission.
    /// Any database connectivity failure is caught and surfaced as a clear message;
    /// it is never allowed to propagate as an unhandled exception.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        // ── Attempt database operations ────────────────────────────────────────
        try
        {
            // Verify that the database is reachable before executing any query.
            // This surfaces a clean "service unavailable" message when SQL Server
            // is not yet connected instead of letting an unhandled exception through.
            var canConnect = await _db.Database.CanConnectAsync();
            if (!canConnect)
            {
                _logger.LogError(
                    "Login failed for user {UserName}: database is not reachable.",
                    model.UserName);

                model.ErrorMessage =
                    "The authentication service is temporarily unavailable because the " +
                    "database cannot be reached. Please try again in a few moments.";
                return View(model);
            }

            // ── Credential verification ────────────────────────────────────────
            // NOTE: A full user-management feature (ASP.NET Core Identity or a
            // custom user table) is not yet implemented. The connectivity guard
            // above is the primary safety net for the "SQL Server unavailable"
            // scenario this action protects against.
            // Once the user store is in place, replace the stub below with a real
            // password hash verification query.
            _logger.LogWarning(
                "Login for user {UserName}: user-store is not yet implemented; " +
                "request will be rejected as invalid credentials.",
                model.UserName);

            ModelState.AddModelError(string.Empty,
                "User accounts are not yet configured. Please contact your administrator.");
            return View(model);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex,
                "Login failed for user {UserName}: SQL Server is not reachable (SqlException).",
                model.UserName);

            model.ErrorMessage =
                "The authentication service is temporarily unavailable. " +
                "The database server could not be reached. Please try again later.";
            return View(model);
        }
        catch (Exception ex) when (IsDatabaseException(ex))
        {
            _logger.LogError(ex,
                "Login failed for user {UserName}: database error during authentication.",
                model.UserName);

            model.ErrorMessage =
                "The authentication service encountered a database error. " +
                "Please try again in a few moments.";
            return View(model);
        }
    }

    // ── Register ──────────────────────────────────────────────────────────────

    /// <summary>Renders the registration form.</summary>
    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    /// <summary>
    /// Processes registration form submission.
    /// Any database connectivity failure is caught and surfaced as a clear message;
    /// it is never allowed to propagate as an unhandled exception.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // ── Attempt database operations ────────────────────────────────────────
        try
        {
            var canConnect = await _db.Database.CanConnectAsync();
            if (!canConnect)
            {
                _logger.LogError(
                    "Registration failed for user {UserName}: database is not reachable.",
                    model.UserName);

                model.ErrorMessage =
                    "Registration is temporarily unavailable because the database " +
                    "cannot be reached. Please try again in a few moments.";
                return View(model);
            }

            // ── User creation ──────────────────────────────────────────────────
            // NOTE: A full user-management feature is not yet implemented.
            // The connectivity guard above is the primary safety net.
            // Once the user store is in place, replace the stub below with a real
            // password hashing + insert operation.
            _logger.LogWarning(
                "Registration for user {UserName}: user-store is not yet implemented.",
                model.UserName);

            model.ErrorMessage =
                "New user registration is not yet enabled. " +
                "Please contact your administrator to request access.";
            return View(model);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex,
                "Registration failed for user {UserName}: SQL Server is not reachable (SqlException).",
                model.UserName);

            model.ErrorMessage =
                "Registration is temporarily unavailable. " +
                "The database server could not be reached. Please try again later.";
            return View(model);
        }
        catch (Exception ex) when (IsDatabaseException(ex))
        {
            _logger.LogError(ex,
                "Registration failed for user {UserName}: database error during registration.",
                model.UserName);

            model.ErrorMessage =
                "Registration encountered a database error. " +
                "Please try again in a few moments.";
            return View(model);
        }
    }

    // ── Logout ────────────────────────────────────────────────────────────────

    /// <summary>Signs the current user out and redirects to the login page.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        _logger.LogInformation("User {UserName} signed out.", User.Identity?.Name ?? "unknown");
        return RedirectToAction(nameof(Login));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns <c>true</c> when <paramref name="ex"/> is a database-layer exception
    /// that is not already handled as a <see cref="SqlException"/>.
    /// Catches EF Core's <see cref="Microsoft.EntityFrameworkCore.DbUpdateException"/>
    /// and <see cref="InvalidOperationException"/>s whose messages indicate a connection
    /// or configuration problem.
    /// </summary>
    private static bool IsDatabaseException(Exception ex) =>
        ex is Microsoft.EntityFrameworkCore.DbUpdateException
        || ex is InvalidOperationException inv
           && (inv.Message.Contains("connection", StringComparison.OrdinalIgnoreCase)
               || inv.Message.Contains("database",  StringComparison.OrdinalIgnoreCase));
}
