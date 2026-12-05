using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Services;

namespace OpenDirectory.Presentation.Api.Filters;

/// <summary>
/// Records a row in page_activity_logs each time a page's data is loaded successfully.
/// The page name comes from <c>X-Screen-Name</c> (sent by the mobile app) or falls back to the attribute value.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class PageActivityAttribute : TypeFilterAttribute
{
    public PageActivityAttribute(string pageName) : base(typeof(PageActivityFilter)) =>
        Arguments = [pageName];
}

public sealed class PageActivityFilter(
    string pageName,
    IPageActivityService activity,
    ICurrentUser currentUser) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        if (executed.Exception is not null && !executed.ExceptionHandled) return;
        if (executed.Result is ObjectResult { StatusCode: >= 400 } or StatusCodeResult { StatusCode: >= 400 }) return;

        var http = context.HttpContext;
        var headers = http.Request.Headers;
        var screen = headers["X-Screen-Name"].ToString();

        await activity.RecordAsync(new PageActivityEntry(
            currentUser.UserId,
            string.IsNullOrWhiteSpace(screen) ? pageName : screen,
            http.Request.Method,
            http.Request.Path.Value ?? string.Empty,
            http.Request.QueryString.HasValue ? http.Request.QueryString.Value : null,
            headers["X-Device-Id"].ToString().NullIfEmpty(),
            headers["X-Platform"].ToString().NullIfEmpty(),
            headers["Accept-Language"].ToString().NullIfEmpty(),
            http.Connection.RemoteIpAddress?.ToString(),
            headers.UserAgent.ToString().NullIfEmpty()),
            http.RequestAborted);
    }
}

internal static class StringExt
{
    public static string? NullIfEmpty(this string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
