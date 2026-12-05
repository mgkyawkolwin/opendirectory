using System.Security.Claims;
using MongoDB.Bson;
using OpenDirectory.Application.Abstractions;

namespace OpenDirectory.Presentation.Web.Shared;

public sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? UserId
    {
        get
        {
            var value = Principal?.FindFirstValue("sub");
            return ObjectId.TryParse(value, out _) ? value : null;
        }
    }

    public bool IsAdmin => Principal?.IsInRole("Admin") == true;
}
