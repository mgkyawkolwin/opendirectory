using Microsoft.AspNetCore.Mvc;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Abstractions;

namespace OpenDirectory.Presentation.Admin.Host.Endpoints;

/// <summary>
/// Same-origin gateway between the Blazor WebAssembly app and the Application layer. A browser cannot reach the
/// database, so every call the portal makes lands here and is delegated to the Application services (which
/// enforce admin-only access themselves). The public mobile API is not involved.
/// </summary>
public static class GatewayExtensions
{
    public const string Prefix = "/bff/v1";
    public const string AdminPolicy = "Admin";
    public const string AuthRateLimitPolicy = "auth";
    private const long MaxBusinessMediaBytes = 5 * 1024 * 1024;

    public static IEndpointRouteBuilder MapGateway(this IEndpointRouteBuilder app)
    {
        var root = app.MapGroup(Prefix);

        MapAuth(root.MapGroup("/auth").RequireRateLimiting(AuthRateLimitPolicy));

        var secured = root.MapGroup(string.Empty).RequireAuthorization(AdminPolicy);
        MapDashboard(secured);
        MapUsers(secured.MapGroup("/users"));
        MapBusinesses(secured.MapGroup("/businesses"));
        MapClaims(secured.MapGroup("/claims"));
        MapCatalog(secured.MapGroup("/catalog"));
        MapActivity(secured.MapGroup("/activity"));

        // Unknown gateway routes must be 404s, not the SPA fallback page.
        root.Map("/{**rest}", () => Results.NotFound());
        return app;
    }

    private static void MapAuth(RouteGroupBuilder group)
    {
        group.MapPost("/login", async (LoginRequest request, IAdminAuthService auth, CancellationToken ct) =>
            Results.Ok(await auth.LoginAsync(request, ct)));

        group.MapPost("/refresh", async (RefreshRequest request, IAdminAuthService auth, CancellationToken ct) =>
            Results.Ok(await auth.RefreshAsync(request, ct)));

        group.MapPost("/logout", async (LogoutRequest request, IAdminAuthService auth, CancellationToken ct) =>
        {
            await auth.LogoutAsync(request, ct);
            return Results.NoContent();
        });
    }

    private static void MapDashboard(RouteGroupBuilder group)
    {
        group.MapGet("/dashboard", async (IDashboardService dashboard, CancellationToken ct, int days = 30) =>
            Results.Ok(await dashboard.GetAsync(days, ct)));
    }

    private static void MapUsers(RouteGroupBuilder group)
    {
        group.MapGet("/", async (IAdminService admin, CancellationToken ct,
            string? search, bool? isActive, UserRole? role, VerificationStatus? verification, int page = 1, int pageSize = 20) =>
            Results.Ok(await admin.GetUsersAsync(new AdminUserQuery
            {
                Search = search,
                IsActive = isActive,
                Role = role,
                Verification = verification,
                Page = page,
                PageSize = pageSize
            }, ct)));

        group.MapGet("/{id}", async (string id, IAdminService admin, CancellationToken ct) =>
            Results.Ok(await admin.GetUserAsync(id, ct)));

        group.MapPost("/", async (AdminCreateUserRequest request, IAdminService admin, CancellationToken ct) =>
        {
            var created = await admin.CreateUserAsync(request, ct);
            return Results.Created($"{Prefix}/users/{created.Id}", created);
        });

        group.MapPut("/{id}", async (string id, AdminUpdateUserRequest request, IAdminService admin, CancellationToken ct) =>
            Results.Ok(await admin.UpdateUserAsync(id, request, ct)));

        group.MapPut("/{id}/verification", async (string id, AdminReviewVerificationRequest request, IAdminService admin, CancellationToken ct) =>
            Results.Ok(await admin.ReviewVerificationAsync(id, request, ct)));

        group.MapPost("/{id}/reset-password", async (string id, AdminResetPasswordRequest request, IAdminService admin, CancellationToken ct) =>
        {
            await admin.ResetUserPasswordAsync(id, request, ct);
            return Results.NoContent();
        });
    }

    private static void MapBusinesses(RouteGroupBuilder group)
    {
        group.MapGet("/", async (IAdminService admin, CancellationToken ct,
            string? search, BusinessStatus? status, string? categoryId, string? countryCode, int page = 1, int pageSize = 20) =>
            Results.Ok(await admin.GetBusinessesAsync(new AdminBusinessListRequest
            {
                Search = search,
                Status = status,
                CategoryId = categoryId,
                CountryCode = countryCode,
                Page = page,
                PageSize = pageSize
            }, ct)));

        group.MapGet("/{id}", async (string id, IBusinessService businesses, CancellationToken ct) =>
            Results.Ok(await businesses.GetAsync(id, ct)));

        group.MapPost("/", async (CreateBusinessRequest request, IBusinessService businesses, CancellationToken ct) =>
        {
            var created = await businesses.CreateAsync(request, ct);
            return Results.Created($"{Prefix}/businesses/{created.Id}", created);
        });

        group.MapPut("/{id}", async (string id, UpdateBusinessRequest request, IBusinessService businesses, CancellationToken ct) =>
            Results.Ok(await businesses.UpdateAsync(id, request, ct)));

        group.MapPut("/{id}/status", async (string id, UpdateBusinessStatusRequest request, IAdminService admin, CancellationToken ct) =>
            Results.Ok(await admin.UpdateBusinessStatusAsync(id, request, ct)));

        group.MapDelete("/{id}", async (string id, IBusinessService businesses, CancellationToken ct) =>
        {
            await businesses.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        group.MapPost("/media", async ([FromForm] BusinessMediaUploadForm form, IBusinessMediaStorage mediaStorage, CancellationToken ct) =>
            {
                if (form.File is null || form.File.Length == 0)
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["file"] = ["Please choose an image file."]
                    });
                }

                if (form.File.Length > MaxBusinessMediaBytes)
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["file"] = [$"Image size cannot exceed {MaxBusinessMediaBytes / (1024 * 1024)} MB."]
                    });
                }

                if (!form.File.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["file"] = ["Only image files are allowed."]
                    });
                }

                try
                {
                    await using var stream = form.File.OpenReadStream();
                    var uploaded = await mediaStorage.UploadImageAsync(form.Kind, stream, form.File.ContentType, form.File.FileName, ct);
                    return Results.Ok(new BusinessMediaUploadResponse(uploaded.ObjectName, uploaded.SignedUrl));
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: ex.Message);
                }
            })
            .DisableAntiforgery();

        group.MapGet("/{id}/ratings", async (string id, IEngagementService engagement, CancellationToken ct,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
            Results.Ok(await engagement.GetRatingsAsync(id, page, pageSize, ct)));

        group.MapGet("/map-preview", async (string url, IMapLinkPreviewResolver resolver, CancellationToken ct) =>
        {
            var imageUrl = await resolver.GetPreviewImageUrlAsync(url, ct);
            return Results.Ok(new MapLinkPreviewResponse(imageUrl));
        });
    }

    private static void MapClaims(RouteGroupBuilder group)
    {
        group.MapGet("/", async (IAdminService admin, CancellationToken ct,
            string? search, ClaimStatus? status, int page = 1, int pageSize = 20) =>
            Results.Ok(await admin.GetClaimsAsync(new ClaimListRequest
            {
                Search = search,
                Status = status,
                Page = page,
                PageSize = pageSize
            }, ct)));

        group.MapGet("/{id}", async (string id, IAdminService admin, CancellationToken ct) =>
            Results.Ok(await admin.GetClaimAsync(id, ct)));

        group.MapPut("/{id}/review", async (string id, AdminReviewClaimRequest request, IAdminService admin, CancellationToken ct) =>
            Results.Ok(await admin.ReviewClaimAsync(id, request, ct)));
    }

    private static void MapCatalog(RouteGroupBuilder group)
    {
        group.MapGet("/categories", async (ICatalogService catalog, CancellationToken ct) =>
            Results.Ok(await catalog.GetCategoriesAsync(ct)));

        group.MapGet("/countries", async (ICatalogService catalog, CancellationToken ct) =>
            Results.Ok(await catalog.GetCountriesAsync(ct)));
    }

    private static void MapActivity(RouteGroupBuilder group)
    {
        group.MapGet("/", async (IAdminService admin, CancellationToken ct,
            string? search, string? platform, DateTime? from, DateTime? to, int page = 1, int pageSize = 20) =>
            Results.Ok(await admin.GetActivityAsync(new ActivityQuery
            {
                Search = search,
                Platform = platform,
                From = from,
                To = to,
                Page = page,
                PageSize = pageSize
            }, ct)));
    }

    private sealed record BusinessMediaUploadForm(BusinessMediaKind Kind, IFormFile File);
}
