using FluentValidation;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Queries;

namespace OpenDirectory.Application.Services;

public sealed class BusinessService(
    IBusinessRepository businesses,
    ICatalogRepository catalog,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IObjectStorageUrlSigner urlSigner,
    IValidator<CreateBusinessRequest> createValidator,
    IValidator<UpdateBusinessRequest> updateValidator,
    ILogger<BusinessService> logger) : IBusinessService
{
    public Task<PagedResult<BusinessSummaryDto>> SearchAsync(BusinessListRequest request, CancellationToken ct) =>
        businesses.SearchAsync(ToQuery(request) with { Status = BusinessStatus.Approved }, ct);

    public Task<PagedResult<BusinessSummaryDto>> GetMineAsync(BusinessListRequest request, CancellationToken ct) =>
        businesses.SearchAsync(ToQuery(request) with { OwnerUserId = RequireUser() }, ct);

    public Task<PagedResult<BusinessSummaryDto>> GetFavoritesAsync(BusinessListRequest request, CancellationToken ct) =>
        businesses.SearchAsync(
            ToQuery(request) with { FavoriteOfUserId = RequireUser(), Status = BusinessStatus.Approved }, ct);

    public async Task<BusinessDetailDto> GetAsync(string id, CancellationToken ct)
    {
        var detail = await businesses.GetDetailAsync(id, currentUser.UserId, ct);
        var visible = detail is not null &&
            (detail.Status == nameof(BusinessStatus.Approved) || currentUser.IsAdmin || detail.OwnerUserId == currentUser.UserId);
        return visible ? detail! : throw NotFound();
    }

    public async Task<BusinessDetailDto> CreateAsync(CreateBusinessRequest request, CancellationToken ct)
    {
        var userId = RequireUser();
        request = request with
        {
            BannerImageUrl = urlSigner.ToObjectName(request.BannerImageUrl),
            LogoImageUrl = urlSigner.ToObjectName(request.LogoImageUrl),
            GalleryImageUrls = ToObjectNames(request.GalleryImageUrls)
        };
        await createValidator.ValidateAndThrowAsync(request, ct);
        await EnsureReferencesAsync(request, ct);

        var business = new Business
        {
            OwnerUserId = userId,
            // Admin-submitted listings go live immediately; everyone else waits for approval.
            Status = currentUser.IsAdmin ? BusinessStatus.Approved : BusinessStatus.Pending
        };
        business.Apply(request);
        businesses.Add(business);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Business created {BusinessId} by {UserId} with status {Status}", business.Id, userId, business.Status);
        return await GetAsync(business.Id, ct);
    }

    public async Task<BusinessDetailDto> UpdateAsync(string id, UpdateBusinessRequest request, CancellationToken ct)
    {
        var userId = RequireUser();
        request = request with
        {
            BannerImageUrl = urlSigner.ToObjectName(request.BannerImageUrl),
            LogoImageUrl = urlSigner.ToObjectName(request.LogoImageUrl),
            GalleryImageUrls = ToObjectNames(request.GalleryImageUrls)
        };
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var business = await businesses.GetByIdAsync(id, ct) ?? throw NotFound();
        EnsureOwnerOrAdmin(business, userId);
        await EnsureReferencesAsync(request, ct);

        business.Apply(request);
        unitOfWork.SetExpectedRowVersion(business, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Business updated {BusinessId} by {UserId}", id, userId);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct)
    {
        var userId = RequireUser();
        var business = await businesses.GetByIdAsync(id, ct) ?? throw NotFound();
        EnsureOwnerOrAdmin(business, userId);

        businesses.Remove(business);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Business deleted {BusinessId} by {UserId}", id, userId);
    }

    // Clients echo the signed URLs they received; only the stored object names are persisted.
    private List<string>? ToObjectNames(List<string>? urls) =>
        urls?.Select(urlSigner.ToObjectName).Where(url => url is not null).Select(url => url!).ToList();

    private async Task EnsureReferencesAsync(BusinessInput input, CancellationToken ct)
    {
        if (!await catalog.CategoryExistsAsync(input.CategoryId, ct))
            throw new NotFoundException(ErrorCodes.CategoryNotFound, "Category not found.");
        if (!await catalog.CountryExistsAsync(input.CountryCode.Trim().ToUpperInvariant(), ct))
            throw new NotFoundException(ErrorCodes.CountryNotFound, "Country not found.");
    }

    private void EnsureOwnerOrAdmin(Business business, string userId)
    {
        if (business.OwnerUserId != userId && !currentUser.IsAdmin)
            throw new ForbiddenException(ErrorCodes.NotOwner, "You do not own this business.");
    }

    private string RequireUser() =>
        currentUser.UserId ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");

    private static NotFoundException NotFound() => new(ErrorCodes.BusinessNotFound, "Business not found.");

    private BusinessQuery ToQuery(BusinessListRequest r)
    {
        var (page, size) = Paging.Normalize(r.Page, r.PageSize);
        return new BusinessQuery
        {
            Search = r.Search.NullIfBlank(),
            CategoryId = r.CategoryId,
            CountryCode = r.CountryCode.NullIfBlank()?.ToUpperInvariant(),
            City = r.City.NullIfBlank(),
            MinRating = r.MinRating,
            Sort = r.Sort,
            Page = page,
            PageSize = size,
            ViewerUserId = currentUser.UserId
        };
    }
}
