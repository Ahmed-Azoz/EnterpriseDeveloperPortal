using System.Reflection;
using EnterpriseDeveloperPortal.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Reflection-based tests that verify the security attribute posture of MVC controllers —
/// no web server required.  These catch accidental removal of authorization attributes or
/// inadvertent re-introduction of [IgnoreAntiforgeryToken] on browser-session mutations.
/// </summary>
public class SecurityAttributeTests
{
    // ── AdminOnly class-level attribute ──────────────────────────────────────

    [Fact(DisplayName = "AdministrationController requires AdminOnly policy at class level")]
    public void AdministrationController_ClassLevel_RequiresAdminOnly()
    {
        var attr = GetClassAuthorize<AdministrationController>();
        Assert.NotNull(attr);
        Assert.Equal("AdminOnly", attr.Policy);
    }

    [Fact(DisplayName = "PermissionsController requires AdminOnly policy at class level")]
    public void PermissionsController_ClassLevel_RequiresAdminOnly()
    {
        var attr = GetClassAuthorize<PermissionsController>();
        Assert.NotNull(attr);
        Assert.Equal("AdminOnly", attr.Policy);
    }

    // ── No [IgnoreAntiforgeryToken] on browser-session mutations ─────────────

    [Theory(DisplayName = "AdministrationController POST/DELETE actions do not bypass antiforgery")]
    [MemberData(nameof(AdministrationMutations))]
    public void AdministrationController_Mutations_DoNotBypassAntiforgery(string methodName)
    {
        AssertNoIgnoreAntiforgery<AdministrationController>(methodName);
    }

    public static TheoryData<string> AdministrationMutations() => new()
    {
        "CreateSetting", "UpdateSetting", "DeleteSetting",
        "ToggleFeatureFlag", "CreateFeatureFlag", "DeleteFeatureFlag",
        "ReadSwagger", "TriggerJob", "ClearCache"
    };

    [Theory(DisplayName = "PermissionsController POST/DELETE actions do not bypass antiforgery")]
    [MemberData(nameof(PermissionsMutations))]
    public void PermissionsController_Mutations_DoNotBypassAntiforgery(string methodName)
    {
        AssertNoIgnoreAntiforgery<PermissionsController>(methodName);
    }

    public static TheoryData<string> PermissionsMutations() => new()
    {
        "RoleSave", "DeleteRole"
    };

    [Theory(DisplayName = "ExplorerController SQL mutation/execution actions do not bypass antiforgery")]
    [MemberData(nameof(ExplorerMutations))]
    public void ExplorerController_Mutations_DoNotBypassAntiforgery(string methodName)
    {
        AssertNoIgnoreAntiforgery<ExplorerController>(methodName);
    }

    public static TheoryData<string> ExplorerMutations() => new()
    {
        "SqlSelect", "SqlUpdate", "SqlDelete"
    };

    [Fact(DisplayName = "ApiExplorerController.Execute does not bypass antiforgery")]
    public void ApiExplorerController_Execute_DoesNotBypassAntiforgery()
        => AssertNoIgnoreAntiforgery<ApiExplorerController>("Execute");

    // ── All controllers require authentication at minimum ────────────────────

    [Theory(DisplayName = "Controllers all require authentication")]
    [InlineData(typeof(AdministrationController))]
    [InlineData(typeof(PermissionsController))]
    [InlineData(typeof(ExplorerController))]
    [InlineData(typeof(ApiExplorerController))]
    [InlineData(typeof(ProjectsController))]
    [InlineData(typeof(AuditController))]
    public void AllControllers_HaveAuthorizeAttribute(Type controllerType)
    {
        var attr = controllerType.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(attr);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static AuthorizeAttribute? GetClassAuthorize<T>()
        => typeof(T).GetCustomAttribute<AuthorizeAttribute>();

    private static void AssertNoIgnoreAntiforgery<T>(string methodName)
    {
        var methods = typeof(T)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.Name == methodName)
            .ToList();

        Assert.True(methods.Any(), $"Method '{methodName}' not found on {typeof(T).Name}.");

        foreach (var method in methods)
        {
            var hasIgnore = method.GetCustomAttribute<IgnoreAntiforgeryTokenAttribute>() is not null;
            Assert.False(hasIgnore,
                $"{typeof(T).Name}.{methodName} must not have [IgnoreAntiforgeryToken] — " +
                "antiforgery should be satisfied via X-XSRF-TOKEN header in adminFetch().");
        }
    }
}
