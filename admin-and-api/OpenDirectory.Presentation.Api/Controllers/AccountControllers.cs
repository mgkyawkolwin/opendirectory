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
