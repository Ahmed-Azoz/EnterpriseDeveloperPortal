using System.Security.Claims;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace EnterpriseDeveloperPortal.Api.Middleware;

public class AuthorizationMiddleware
{
    private readonly RequestDelegate _next;

    public AuthorizationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ICurrentUserService currentUser)
    {
        // If user is authenticated, populate current user service via claims
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            // nothing to do here — CurrentUserService reads directly from HttpContext
        }

        await _next(context);
    }
}
