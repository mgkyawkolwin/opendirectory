using FluentValidation;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Queries;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Services;

/// <summary>Lets users claim ownership of a listing by supplying proof; administrators decide.</summary>
public sealed class ClaimService(
    IClaimRepository claims,
    IBusinessRepository businesses,
    IUserRepository users,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IObjectStorageUrlSigner urlSigner,
    IValidator<UpdateClaimRequest> updateValidator,
    ILogger<ClaimService> logger) : IClaimService
{
    public async Task<ClaimDto> CreateAsync(string businessId, CancellationToken ct)
    {
        var userId = RequireUser();
        var business = await businesses.GetByIdAsync(businessId, ct);
        if (business is null || business.Status != BusinessStatus.Approved)
            throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");
        if (business.OwnerUserId == userId)
            throw new BusinessRuleException(ErrorCodes.AlreadyOwner, "You already own this business.");

        // One open claim per user and business: asking again simply returns it (flagged so the app can tell the user).
        var claim = await claims.FindPendingAsync(businessId, userId, ct);
        if (claim is null)
        {
            claim = new BusinessClaim { BusinessId = businessId, UserId = userId };
            claims.Add(claim);

            // Confirm to the claimant and let the current owner know someone wants the listing.
            if (await users.GetByIdAsync(userId, ct) is { } claimant)
            {
                notifications.Add(NotificationFactory.ClaimSubmitted(claimant, business.Name));
                if (await users.GetByIdAsync(business.OwnerUserId, ct) is { } owner)
                    notifications.Add(NotificationFactory.ClaimReceived(owner, claimant.DisplayName, business.Name));
            }

            await unitOfWork.SaveChangesAsync(ct);
            logger.LogInformation("Claim {ClaimId} opened on business {BusinessId} by {UserId}", claim.Id, businessId, userId);
            return await LoadDtoAsync(claim.Id, ct);
        }

        return (await LoadDtoAsync(claim.Id, ct)) with { AlreadyExisted = true };
    }

    public Task<PagedResult<ClaimDto>> GetMineAsync(ClaimListRequest request, CancellationToken ct)
    {
        var (page, size) = Paging.Normalize(request.Page, request.PageSize);
        return claims.SearchAsync(new ClaimQuery { UserId = RequireUser(), Status = request.Status, Page = page, PageSize = size }, ct);
    }

    public async Task<ClaimDto> GetAsync(string id, CancellationToken ct)
    {
        var userId = RequireUser();
        var dto = await claims.GetDtoAsync(id, ct);
        return dto is not null && (dto.UserId == userId || currentUser.IsAdmin)
            ? dto
            : throw new NotFoundException(ErrorCodes.ClaimNotFound, "Claim not found.");
    }

    public async Task<ClaimDto> UpdateAsync(string id, UpdateClaimRequest request, CancellationToken ct)
    {
        var userId = RequireUser();

        // Clients echo signed URLs back; keep only the stored object names.
        request = request with
        {
            DocumentUrls = request.DocumentUrls?
                .Select(urlSigner.ToObjectName)
                .Where(url => url is not null)
                .Select(url => url!)
                .Distinct(StringComparer.Ordinal)
                .ToList()
        };
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var claim = await claims.GetByIdAsync(id, ct);
        if (claim is null || claim.UserId != userId)
            throw new NotFoundException(ErrorCodes.ClaimNotFound, "Claim not found.");
        if (claim.Status != ClaimStatus.Pending)
            throw new BusinessRuleException(ErrorCodes.ClaimNotEditable, "This claim has already been reviewed.");

        claim.Notes = request.Notes.NullIfBlank();
        claim.LegalName = request.LegalName.NullIfBlank();
        claim.ContactPhone = request.ContactPhone.NullIfBlank();
        claim.ContactEmail = request.ContactEmail.NullIfBlank();
        claim.DocumentUrls = request.DocumentUrls ?? [];
        unitOfWork.SetExpectedRowVersion(claim, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Claim {ClaimId} updated by {UserId}", id, userId);
        return await LoadDtoAsync(id, ct);
    }

    private async Task<ClaimDto> LoadDtoAsync(string id, CancellationToken ct) =>
        await claims.GetDtoAsync(id, ct) ?? throw new NotFoundException(ErrorCodes.ClaimNotFound, "Claim not found.");

    private string RequireUser() =>
        currentUser.UserId ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
}
