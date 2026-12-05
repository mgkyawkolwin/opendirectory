using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OpenDirectory.Presentation.Api.Filters;
using OpenDirectory.Application.Services;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Presentation.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct) =>
        Ok(await auth.RegisterAsync(request, ct));

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await auth.LoginAsync(request, ct));

    [HttpPost("social")]
    public async Task<ActionResult<AuthResponse>> Social(SocialLoginRequest request, CancellationToken ct) =>
        Ok(await auth.SocialLoginAsync(request, ct));

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken ct) =>
        Ok(await auth.RefreshAsync(request, ct));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(request, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/users")]
[Authorize]
public sealed class UsersController(IUserService users) : ControllerBase
{
    [HttpGet("me")]
    [PageActivity("Profile")]
    public async Task<ActionResult<UserDto>> GetMe(CancellationToken ct) => Ok(await users.GetCurrentAsync(ct));

    [HttpPut("me")]
    public async Task<ActionResult<UserDto>> UpdateMe(UpdateProfileRequest request, CancellationToken ct) =>
        Ok(await users.UpdateCurrentAsync(request, ct));

    [HttpPost("me/verification")]
    public async Task<ActionResult<UserDto>> SubmitVerification(SubmitVerificationRequest request, CancellationToken ct) =>
        Ok(await users.SubmitVerificationAsync(request, ct));
}

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController(INotificationService notifications) : ControllerBase
{
    [HttpGet]
    [PageActivity("Notifications")]
    public async Task<ActionResult<PagedResult<NotificationDto>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Ok(await notifications.GetMineAsync(page, pageSize, ct));

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountDto>> UnreadCount(CancellationToken ct) =>
        Ok(await notifications.GetUnreadCountAsync(ct));

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(ct);
        return NoContent();
    }

    [HttpGet("{id}")]
    [PageActivity("NotificationDetail")]
    public async Task<ActionResult<NotificationDto>> Get(string id, CancellationToken ct) =>
        Ok(await notifications.GetAsync(id, ct));

    [HttpPost("{id}/read")]
    public async Task<ActionResult<NotificationDto>> MarkRead(string id, CancellationToken ct) =>
        Ok(await notifications.MarkReadAsync(id, ct));
}

[ApiController]
[Route("api/v1")]
public sealed class CatalogController(ICatalogService catalog) : ControllerBase
{
    [HttpGet("categories")]
    [PageActivity("Categories")]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> Categories(CancellationToken ct) =>
        Ok(await catalog.GetCategoriesAsync(ct));

    [HttpGet("countries")]
    [PageActivity("Countries")]
    public async Task<ActionResult<IReadOnlyList<CountryDto>>> Countries(CancellationToken ct) =>
        Ok(await catalog.GetCountriesAsync(ct));
}
