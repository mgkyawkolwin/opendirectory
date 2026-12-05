using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenDirectory.Presentation.Api.Filters;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Services;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Presentation.Api.Controllers;

[ApiController]
[Route("api/v1/businesses")]
public sealed class BusinessesController(IBusinessService businesses, IEngagementService engagement, IMapLinkPreviewResolver mapPreviewResolver) : ControllerBase
{
    [HttpGet]
    [PageActivity("Explore")]
    public async Task<ActionResult<PagedResult<BusinessSummaryDto>>> Search([FromQuery] BusinessListRequest request, CancellationToken ct) =>
        Ok(await businesses.SearchAsync(request, ct));

    [HttpGet("mine")]
    [Authorize]
    [PageActivity("MyBusinesses")]
    public async Task<ActionResult<PagedResult<BusinessSummaryDto>>> Mine([FromQuery] BusinessListRequest request, CancellationToken ct) =>
        Ok(await businesses.GetMineAsync(request, ct));

    [HttpGet("favorites")]
    [Authorize]
    [PageActivity("Favorites")]
    public async Task<ActionResult<PagedResult<BusinessSummaryDto>>> Favorites([FromQuery] BusinessListRequest request, CancellationToken ct) =>
        Ok(await businesses.GetFavoritesAsync(request, ct));

    [HttpGet("{id}")]
    [PageActivity("BusinessDetail")]
    public async Task<ActionResult<BusinessDetailDto>> Get(string id, CancellationToken ct) =>
        Ok(await businesses.GetAsync(id, ct));

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<BusinessDetailDto>> Create(CreateBusinessRequest request, CancellationToken ct)
    {
        var created = await businesses.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<ActionResult<BusinessDetailDto>> Update(string id, UpdateBusinessRequest request, CancellationToken ct) =>
        Ok(await businesses.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        await businesses.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPut("{id}/like")]
    [Authorize]
    public async Task<ActionResult<BusinessEngagementDto>> Like(string id, CancellationToken ct) =>
        Ok(await engagement.LikeAsync(id, ct));

    [HttpDelete("{id}/like")]
    [Authorize]
    public async Task<ActionResult<BusinessEngagementDto>> Unlike(string id, CancellationToken ct) =>
        Ok(await engagement.UnlikeAsync(id, ct));

    [HttpPut("{id}/favorite")]
    [Authorize]
    public async Task<ActionResult<BusinessEngagementDto>> Favorite(string id, CancellationToken ct) =>
        Ok(await engagement.FavoriteAsync(id, ct));

    [HttpDelete("{id}/favorite")]
    [Authorize]
    public async Task<ActionResult<BusinessEngagementDto>> Unfavorite(string id, CancellationToken ct) =>
        Ok(await engagement.UnfavoriteAsync(id, ct));

    [HttpPut("{id}/rating")]
    [Authorize]
    public async Task<ActionResult<BusinessEngagementDto>> Rate(string id, RateBusinessRequest request, CancellationToken ct) =>
        Ok(await engagement.RateAsync(id, request, ct));

    [HttpDelete("{id}/rating")]
    [Authorize]
    public async Task<ActionResult<BusinessEngagementDto>> RemoveRating(string id, CancellationToken ct) =>
        Ok(await engagement.RemoveRatingAsync(id, ct));

    [HttpGet("{id}/ratings")]
    [PageActivity("BusinessRatings")]
    public async Task<ActionResult<PagedResult<RatingDto>>> Ratings(
        string id, [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken ct = default) =>
        Ok(await engagement.GetRatingsAsync(id, page, pageSize, ct));

    [HttpGet("map-preview")]
    [PageActivity("MapPreview")]
    public async Task<ActionResult<MapLinkPreviewResponse>> MapPreview([FromQuery] string url, CancellationToken ct)
    {
        var imageUrl = await mapPreviewResolver.GetPreviewImageUrlAsync(url, ct);
        return Ok(new MapLinkPreviewResponse(imageUrl));
    }
}

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
public sealed class AdminController(IAdminService admin) : ControllerBase
{
    [HttpGet("users")]
    public async Task<ActionResult<PagedResult<AdminUserDto>>> Users([FromQuery] AdminUserQuery query, CancellationToken ct) =>
        Ok(await admin.GetUsersAsync(query, ct));

    [HttpPatch("users/{id}")]
    public async Task<ActionResult<AdminUserDto>> UpdateUser(string id, AdminUpdateUserRequest request, CancellationToken ct) =>
        Ok(await admin.UpdateUserAsync(id, request, ct));

    [HttpGet("businesses")]
    public async Task<ActionResult<PagedResult<BusinessSummaryDto>>> Businesses([FromQuery] AdminBusinessListRequest request, CancellationToken ct) =>
        Ok(await admin.GetBusinessesAsync(request, ct));

    [HttpPatch("businesses/{id}/status")]
    public async Task<ActionResult<BusinessDetailDto>> UpdateBusinessStatus(string id, UpdateBusinessStatusRequest request, CancellationToken ct) =>
        Ok(await admin.UpdateBusinessStatusAsync(id, request, ct));

    [HttpPatch("users/{id}/verification")]
    public async Task<ActionResult<AdminUserDto>> ReviewVerification(string id, AdminReviewVerificationRequest request, CancellationToken ct) =>
        Ok(await admin.ReviewVerificationAsync(id, request, ct));

    [HttpGet("claims")]
    public async Task<ActionResult<PagedResult<ClaimDto>>> Claims([FromQuery] ClaimListRequest request, CancellationToken ct) =>
        Ok(await admin.GetClaimsAsync(request, ct));

    [HttpGet("claims/{id}")]
    public async Task<ActionResult<ClaimDto>> Claim(string id, CancellationToken ct) =>
        Ok(await admin.GetClaimAsync(id, ct));

    [HttpPatch("claims/{id}/review")]
    public async Task<ActionResult<ClaimDto>> ReviewClaim(string id, AdminReviewClaimRequest request, CancellationToken ct) =>
        Ok(await admin.ReviewClaimAsync(id, request, ct));
}

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class ClaimsController(IClaimService claims) : ControllerBase
{
    /// <summary>Opens a claim on a listing (idempotent: returns the caller's open claim if there is one).</summary>
    [HttpPost("businesses/{businessId}/claims")]
    public async Task<ActionResult<ClaimDto>> Create(string businessId, CancellationToken ct) =>
        Ok(await claims.CreateAsync(businessId, ct));

    [HttpGet("claims")]
    [PageActivity("MyClaims")]
    public async Task<ActionResult<PagedResult<ClaimDto>>> Mine([FromQuery] ClaimListRequest request, CancellationToken ct) =>
        Ok(await claims.GetMineAsync(request, ct));

    [HttpGet("claims/{id}")]
    [PageActivity("ClaimDetail")]
    public async Task<ActionResult<ClaimDto>> Get(string id, CancellationToken ct) =>
        Ok(await claims.GetAsync(id, ct));

    [HttpPut("claims/{id}")]
    public async Task<ActionResult<ClaimDto>> Update(string id, UpdateClaimRequest request, CancellationToken ct) =>
        Ok(await claims.UpdateAsync(id, request, ct));
}
