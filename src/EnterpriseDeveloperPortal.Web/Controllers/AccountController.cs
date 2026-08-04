using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Handles user authentication (login / logout) and self-service registration.
/// Depends only on <see cref="IAuthenticationProvider"/> — it never knows which
/// concrete provider (Local Identity, Company SSO, …) is active.
/// </summary>
public class AccountController : Controller
{
    private readonly IAuthenticationProvider    _authProvider;
    private readonly ILogger<AccountController> _logger;

    /// <summary>Initialises the controller with required services.</summary>
    public AccountController(
        IAuthenticationProvider    authProvider,
        ILogger<AccountController> logger)
    {
        _authProvider = authProvider;
        _logger       = logger;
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
    /// Delegates credential verification to <see cref="IAuthenticationProvider"/>;
    /// on success issues the application cookie and redirects to <paramref name="returnUrl"/>.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var result = await _authProvider.LoginAsync(model.UserName, model.Password);

            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Login failed for user {UserName}: {Error}", model.UserName, result.ErrorMessage);
                ModelState.AddModelError(string.Empty, result.ErrorMessage!);
                return View(model);
            }

            // Issue the application cookie using the principal built by the provider.
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                result.Principal!,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc   = model.RememberMe
                        ? DateTimeOffset.UtcNow.AddDays(14)
                        : DateTimeOffset.UtcNow.AddHours(8),
                });

            _logger.LogInformation("User {UserName} signed in.", model.UserName);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Dashboard");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Unexpected error during login for user {UserName}.", model.UserName);

            model.ErrorMessage =
                "An unexpected error occurred during sign-in. Please try again in a few moments.";
            return View(model);
        }
    }

    // ── Register ──────────────────────────────────────────────────────────────

    /// <summary>Renders the registration form.</summary>
    [HttpGet]
    public IActionResult Register()
        => View(new RegisterViewModel());

    /// <summary>
    /// Processes registration form submission.
    /// Delegates account creation to <see cref="IAuthenticationProvider"/>;
    /// on success signs the new user in immediately.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var result = await _authProvider.RegisterAsync(
                model.UserName, model.Email, model.Password);

            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Registration failed for user {UserName}: {Error}",
                    model.UserName, result.ErrorMessage);
                model.ErrorMessage = result.ErrorMessage;
                return View(model);
            }

            // Sign the newly-registered user in automatically.
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                result.Principal!);

            _logger.LogInformation(
                "User {UserName} registered and signed in successfully.", model.UserName);

            return RedirectToAction("Index", "Dashboard");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Unexpected error during registration for user {UserName}.", model.UserName);

            model.ErrorMessage =
                "An unexpected error occurred during registration. Please try again in a few moments.";
            return View(model);
        }
    }

    // ── Logout ────────────────────────────────────────────────────────────────

    /// <summary>Signs the current user out and redirects to the login page.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userName = User.Identity?.Name ?? "unknown";

        // Give the provider a chance to perform any remote session clean-up first.
        await _authProvider.SignOutAsync();

        // Always remove the application cookie regardless of provider outcome.
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        _logger.LogInformation("User {UserName} signed out.", userName);
        return RedirectToAction(nameof(Login));
    }
}
