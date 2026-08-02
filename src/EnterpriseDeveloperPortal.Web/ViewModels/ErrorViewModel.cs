namespace EnterpriseDeveloperPortal.Web.ViewModels;

/// <summary>
/// View model passed to the <c>~/Views/Home/Error.cshtml</c> view.
/// Contains only a correlation identifier — never a stack trace or raw exception message —
/// so users can quote it to support without receiving sensitive server-side details.
/// </summary>
public class ErrorViewModel
{
    /// <summary>
    /// Gets or sets the ASP.NET Core trace identifier for the failed request
    /// (<see cref="Microsoft.AspNetCore.Http.HttpContext.TraceIdentifier"/>).
    /// </summary>
    public string TraceId { get; set; } = string.Empty;
}
