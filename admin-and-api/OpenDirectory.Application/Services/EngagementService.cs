using FluentValidation;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Application.Services;

public sealed class EngagementService(
    IBusinessRepository businesses,
    IEngagementRepository engagement,
    IUserRepository users,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<RateBusinessRequest> rateValidator,
    ILogger<EngagementService> logger) : IEngagementService
{
    public Task<BusinessEngagementDto> LikeAsync(string businessId, CancellationToken ct) =>
        MutateAsync(businessId, async (business, userId) =>
        {
            if (await engagement.FindLikeAsync(businessId, userId, ct) is not null) return;
            engagement.Add(new BusinessLike { BusinessId = businessId, UserId = userId });
            await NotifyOwnerAsync(business, userId, NotificationFactory.Liked, ct);
            await unitOfWork.SaveChangesAsync(ct);
            await engagement.AdjustLikeCountAsync(businessId, +1, ct);
        }, ct);

    public Task<BusinessEngagementDto> UnlikeAsync(string businessId, CancellationToken ct) =>
        MutateAsync(businessId, async (_, userId) =>
        {
            var like = await engagement.FindLikeAsync(businessId, userId, ct);
            if (like is null) return;
            engagement.Remove(like);
            await unitOfWork.SaveChangesAsync(ct);
            await engagement.AdjustLikeCountAsync(businessId, -1, ct);
        }, ct, requireApproved: false);

    public Task<BusinessEngagementDto> FavoriteAsync(string businessId, CancellationToken ct) =>
        MutateAsync(businessId, async (business, userId) =>
        {
            if (await engagement.FindFavoriteAsync(businessId, userId, ct) is not null) return;
            engagement.Add(new BusinessFavorite { BusinessId = businessId, UserId = userId });
            await NotifyOwnerAsync(business, userId, NotificationFactory.Favorited, ct);
            await unitOfWork.SaveChangesAsync(ct);
            await engagement.AdjustFavoriteCountAsync(businessId, +1, ct);
        }, ct);

    public Task<BusinessEngagementDto> UnfavoriteAsync(string businessId, CancellationToken ct) =>
        MutateAsync(businessId, async (_, userId) =>
        {
            var favorite = await engagement.FindFavoriteAsync(businessId, userId, ct);
            if (favorite is null) return;
            engagement.Remove(favorite);
            await unitOfWork.SaveChangesAsync(ct);
            await engagement.AdjustFavoriteCountAsync(businessId, -1, ct);
        }, ct, requireApproved: false);

    public async Task<BusinessEngagementDto> RateAsync(string businessId, RateBusinessRequest request, CancellationToken ct)
    {
        await rateValidator.ValidateAndThrowAsync(request, ct);

        return await MutateAsync(businessId, async (business, userId) =>
        {
            if (business.OwnerUserId == userId)
                throw new BusinessRuleException(ErrorCodes.CannotRateOwnBusiness, "You cannot rate your own business.");

            var rating = await engagement.FindRatingAsync(businessId, userId, ct);
            if (rating is null)
            {
                engagement.Add(new BusinessRating
                {
                    BusinessId = businessId,
                    UserId = userId,
                    Rating = request.Rating,
                    Comment = request.Comment.NullIfBlank()
                });
            }
            else
            {
                rating.Rating = request.Rating;
                rating.Comment = request.Comment.NullIfBlank();
            }

            await NotifyOwnerAsync(business, userId,
                (owner, actor, name) => NotificationFactory.Rated(owner, actor, name, request.Rating, request.Comment), ct);
            await unitOfWork.SaveChangesAsync(ct);
            await engagement.RecalculateRatingAsync(businessId, ct);
        }, ct);
    }

    public Task<BusinessEngagementDto> RemoveRatingAsync(string businessId, CancellationToken ct) =>
        MutateAsync(businessId, async (_, userId) =>
        {
            var rating = await engagement.FindRatingAsync(businessId, userId, ct)
                ?? throw new NotFoundException(ErrorCodes.RatingNotFound, "Rating not found.");
            engagement.Remove(rating);
            await unitOfWork.SaveChangesAsync(ct);
            await engagement.RecalculateRatingAsync(businessId, ct);
        }, ct, requireApproved: false);

    public async Task<PagedResult<RatingDto>> GetRatingsAsync(string businessId, int page, int pageSize, CancellationToken ct)
    {
        var detail = await businesses.GetDetailAsync(businessId, currentUser.UserId, ct);
        if (detail is null || (detail.Status != nameof(BusinessStatus.Approved) && !currentUser.IsAdmin && detail.OwnerUserId != currentUser.UserId))
            throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");

        var (p, s) = Paging.Normalize(page, pageSize);
        return await engagement.GetRatingsAsync(businessId, p, s, ct);
    }

    public async Task<RatingReportSubmittedDto> ReportRatingAsync(string ratingId, ReportRatingRequest request, CancellationToken ct)
    {
        var reporterId = currentUser.UserId ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        var rating = await engagement.GetRatingAsync(ratingId, ct)
            ?? throw new NotFoundException(ErrorCodes.RatingNotFound, "Rating not found.");

        var existing = await engagement.FindRatingReportAsync(ratingId, reporterId, ct);
        if (existing is not null)
            return new RatingReportSubmittedDto(existing.Id, existing.Status.ToString());

        var report = new RatingReport
        {
            RatingId = rating.Id,
            ReporterUserId = reporterId,
            Reason = request.Reason.NullIfBlank(),
            Status = RatingReportStatus.Pending
        };
        engagement.Add(report);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Rating {RatingId} reported by {UserId}", ratingId, reporterId);
        return new RatingReportSubmittedDto(report.Id, report.Status.ToString());
    }

    /// <summary>Queues an in-app message for the business owner (saved with the caller's next SaveChanges).</summary>
    private async Task NotifyOwnerAsync(Business business, string actorId, Func<User, string, string, Notification> build, CancellationToken ct)
    {
        if (business.OwnerUserId == actorId) return;

        var owner = await users.GetByIdAsync(business.OwnerUserId, ct);
        var actor = await users.GetByIdAsync(actorId, ct);
        if (owner is null || actor is null) return;
        notifications.Add(build(owner, actor.DisplayName, business.Name));
    }

    private async Task<BusinessEngagementDto> MutateAsync(
        string businessId,
        Func<Business, string, Task> action,
        CancellationToken ct,
        bool requireApproved = true)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        var business = await businesses.GetByIdAsync(businessId, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");
        if (requireApproved && business.Status != BusinessStatus.Approved)
            throw new BusinessRuleException(ErrorCodes.BusinessNotApproved, "The business is not available.");

        await unitOfWork.ExecuteInTransactionAsync(() => action(business, userId), ct);
        logger.LogInformation("Engagement changed on {BusinessId} by {UserId}", businessId, userId);

        return await engagement.GetEngagementAsync(businessId, userId, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");
    }
}
