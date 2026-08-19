using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace EnterpriseDeveloperPortal.Web.Services;

/// <summary>
/// Wraps the default <see cref="AuthorizationMiddlewareResultHandler"/> so that unauthenticated
/// browser/page requests receive a 302 redirect to the Login page instead of a bare 401.
/// </summary>
/// <remarks>
/// Root cause: controllers such as <c>PermissionsController</c> and <c>ProjectsController</c> are
/// decorated with <c>[Authorize(AuthenticationSchemes = "Cookie,Bearer")]</c> so that both
/// interactive browser sessions (Cookie) and Ajax/API callers (Bearer JWT) can authenticate.
/// When authorization fails for an unauthenticated caller, ASP.NET Core's authorization
/// middleware challenges every scheme listed on the policy. The Cookie handler issues a 302
/// redirect to <c>/Account/Login</c>, but the JwtBearer handler runs afterwards and unconditionally
/// overwrites the response with a bare 401 + WWW-Authenticate header — which is why Chrome saw a
/// 401 instead of being redirected to the login page.
///
/// This handler intercepts the "not authenticated, no result written yet" case for requests that
/// look like a browser page navigation (an HTML <c>Accept</c> header and no explicit
/// <c>Authorization</c> header) and issues the login redirect itself, before the JwtBearer
/// challenge gets a chance to overwrite the response. Requests that carry an explicit Bearer
/// token, or that ask for JSON/AJAX (e.g. <c>X-Requested-With: XMLHttpRequest</c> or an
/// <c>Accept: application/json</c> header), keep the existing 401/403 API behavior untouched.
/// Authenticated-but-forbidden (AdminOnly policy failure) requests always fall through to the
/// default handler, which returns 403 as before.
/// </remarks>
public sealed class BrowserRedirectAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged && LooksLikeBrowserPageRequest(context))
        {
            var returnUrl = context.Request.Path + context.Request.QueryString;
            context.Response.Redirect($"/Account/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}");
            return;
        }

        // Forbidden (authenticated but not authorized, e.g. AdminOnly) and API/Ajax challenges
        // continue to use the default behavior (403 / 401 respectively).
        await _default.HandleAsync(next, context, policy, authorizeResult);
    }

    private static bool LooksLikeBrowserPageRequest(HttpContext context)
    {
        var request = context.Request;

        // Explicit bearer token => treat as an API caller, never redirect.
        if (request.Headers.ContainsKey("Authorization"))
            return false;

        // Ajax calls (adminFetch()/fetch) identify themselves so 401 JSON handling keeps working.
        if (request.Headers.TryGetValue("X-Requested-With", out var xrw) &&
            xrw.ToString().Equals("XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
            return false;

        var accept = request.Headers.Accept.ToString();
        if (accept.Contains("application/json", StringComparison.OrdinalIgnoreCase))
            return false;

        // Only redirect top-level GET navigations that accept HTML.
        return HttpMethods.IsGet(request.Method) &&
               accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
    }
}
