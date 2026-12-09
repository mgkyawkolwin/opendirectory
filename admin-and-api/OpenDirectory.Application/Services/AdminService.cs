using FluentValidation;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Queries;

namespace OpenDirectory.Application.Services;

/// <summary>Back-office operations used by the admin portal.</summary>
public sealed class AdminService(
    IUserRepository users,
    IBusinessRepository businesses,
    IClaimRepository claims,
    IEngagementRepository engagement,
    IBusinessReportRepository businessReports,
    INotificationRepository notifications,
    IRefreshTokenRepository refreshTokens,
    IPageActivityRepository activity,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    IClock clock,
    IObjectStorageUrlSigner urlSigner,
    IValidator<AdminReviewVerificationRequest> reviewVerificationValidator,
    IValidator<AdminReviewClaimRequest> reviewClaimValidator,
    IValidator<AdminCreateUserRequest> createUserValidator,
    IValidator<AdminUpdateUserRequest> updateUserValidator,
    IValidator<AdminResetPasswordRequest> resetPasswordValidator,
    IValidator<UpdateBusinessStatusRequest> statusValidator,
    ILogger<AdminService> logger) : IAdminService
{
    public Task<PagedResult<AdminUserDto>> GetUsersAsync(AdminUserQuery query, CancellationToken ct)
    {
        RequireAdmin();
        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        return users.SearchAsync(query with { Page = page, PageSize = size, Search = query.Search.NullIfBlank() }, ct);
    }

    public async Task<AdminUserDto> GetUserAsync(string id, CancellationToken ct)
    {
        RequireAdmin();
        return (await LoadUserAsync(id, ct)).ToAdminDto(urlSigner);
    }

    public async Task<AdminUserDto> CreateUserAsync(AdminCreateUserRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await createUserValidator.ValidateAndThrowAsync(request, ct);

        var username = request.Username.Trim().ToLowerInvariant();
        if (await users.GetByUsernameAsync(username, ct) is not null)
            throw new ConflictException(ErrorCodes.UsernameTaken, "This user name is already taken.");

        var email = request.Email.NullIfBlank()?.ToLowerInvariant() ?? string.Empty;
        if (email.Length > 0 && await users.GetByEmailAsync(email, ct) is not null)
            throw new ConflictException(ErrorCodes.EmailTaken, "An account with this email already exists.");

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = passwordHasher.Hash(request.Password),
            DisplayName = request.DisplayName.Trim(),
            Role = request.Role,
            PreferredLanguage = request.PreferredLanguage
        };
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Admin {AdminId} created user {UserId} with role {Role}", adminId, user.Id, user.Role);
        return user.ToAdminDto(urlSigner);
    }

    public async Task<AdminUserDto> UpdateUserAsync(string id, AdminUpdateUserRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await updateUserValidator.ValidateAndThrowAsync(request, ct);

        var user = await LoadUserAsync(id, ct);
        if (user.Id == adminId && (request.IsActive == false || request.Role == UserRole.User))
            throw new BusinessRuleException(ErrorCodes.CannotChangeOwnAccess, "Admins cannot disable or demote themselves.");

        var disabling = user.IsActive && request.IsActive == false;
        if (request.DisplayName is not null) user.DisplayName = request.DisplayName.Trim();
        if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;
        if (request.Role.HasValue) user.Role = request.Role.Value;

        unitOfWork.SetExpectedRowVersion(user, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        // A disabled account must not be able to keep refreshing its sessions.
        if (disabling) await refreshTokens.RevokeAllForUserAsync(user.Id, clock.UtcNow, ct);

        logger.LogInformation("Admin {AdminId} updated user {UserId}", adminId, id);
        return user.ToAdminDto(urlSigner);
    }

    public async Task ResetUserPasswordAsync(string id, AdminResetPasswordRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await resetPasswordValidator.ValidateAndThrowAsync(request, ct);

        var user = await LoadUserAsync(id, ct);
        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        await unitOfWork.SaveChangesAsync(ct);
        await refreshTokens.RevokeAllForUserAsync(user.Id, clock.UtcNow, ct);

        logger.LogInformation("Admin {AdminId} reset the password of user {UserId}", adminId, id);
    }

    public async Task<AdminUserDto> ReviewVerificationAsync(string id, AdminReviewVerificationRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await reviewVerificationValidator.ValidateAndThrowAsync(request, ct);

        var user = await LoadUserAsync(id, ct);
        user.VerificationStatus = request.Status;
        user.VerificationNote = request.Note.NullIfBlank();
        notifications.Add(NotificationFactory.Verification(user, request.Status));

        unitOfWork.SetExpectedRowVersion(user, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Admin {AdminId} set verification of user {UserId} to {Status}", adminId, id, request.Status);
        return user.ToAdminDto(urlSigner);
    }

    public Task<PagedResult<ClaimDto>> GetClaimsAsync(ClaimListRequest request, CancellationToken ct)
    {
        RequireAdmin();
        var (page, size) = Paging.Normalize(request.Page, request.PageSize);
        return claims.SearchAsync(new ClaimQuery { Search = request.Search.NullIfBlank(), Status = request.Status, Page = page, PageSize = size }, ct);
    }

    public async Task<ClaimDto> GetClaimAsync(string id, CancellationToken ct)
    {
        RequireAdmin();
        return await claims.GetDtoAsync(id, ct) ?? throw new NotFoundException(ErrorCodes.ClaimNotFound, "Claim not found.");
    }

    public async Task<ClaimDto> ReviewClaimAsync(string id, AdminReviewClaimRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await reviewClaimValidator.ValidateAndThrowAsync(request, ct);

        var claim = await claims.GetByIdAsync(id, ct) ?? throw new NotFoundException(ErrorCodes.ClaimNotFound, "Claim not found.");
        if (claim.Status != ClaimStatus.Pending)
            throw new BusinessRuleException(ErrorCodes.ClaimNotEditable, "This claim has already been reviewed.");

        var now = clock.UtcNow;
        claim.Status = request.Status;
        claim.ReviewNote = request.ReviewNote.NullIfBlank();
        claim.ReviewedAt = now;
        unitOfWork.SetExpectedRowVersion(claim, request.RowVersion);

        var claimBusiness = await businesses.GetByIdAsync(claim.BusinessId, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");
        if (await users.GetByIdAsync(claim.UserId, ct) is { } claimant)
            notifications.Add(NotificationFactory.ClaimDecision(claimant, claimBusiness.Name, request.Status == ClaimStatus.Approved, claim.ReviewNote));

        if (request.Status == ClaimStatus.Approved)
        {
            claimBusiness.OwnerUserId = claim.UserId;

            // Only one claimant can win; the other open claims on the same listing are closed.
            foreach (var other in await claims.GetPendingForBusinessAsync(claim.BusinessId, ct))
            {
                if (other.Id == claim.Id) continue;
                other.Status = ClaimStatus.Rejected;
                other.ReviewNote = "Another claim for this business was approved.";
                other.ReviewedAt = now;
                if (await users.GetByIdAsync(other.UserId, ct) is { } loser)
                    notifications.Add(NotificationFactory.ClaimDecision(loser, claimBusiness.Name, false, other.ReviewNote));
            }
        }

        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Admin {AdminId} set claim {ClaimId} to {Status}", adminId, id, request.Status);
        return await claims.GetDtoAsync(id, ct) ?? throw new NotFoundException(ErrorCodes.ClaimNotFound, "Claim not found.");
    }

    public Task<PagedResult<BusinessSummaryDto>> GetBusinessesAsync(AdminBusinessListRequest request, CancellationToken ct)
    {
        RequireAdmin();
        var (page, size) = Paging.Normalize(request.Page, request.PageSize);
        return businesses.SearchAsync(new BusinessQuery
        {
            Search = request.Search.NullIfBlank(),
            Status = request.Status,
            CategoryId = request.CategoryId,
            CountryCode = request.CountryCode.NullIfBlank()?.ToUpperInvariant(),
            Page = page,
            PageSize = size,
            ViewerUserId = currentUser.UserId
        }, ct);
    }

    public async Task<BusinessDetailDto> UpdateBusinessStatusAsync(string id, UpdateBusinessStatusRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await statusValidator.ValidateAndThrowAsync(request, ct);

        var business = await businesses.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");
        business.Status = request.Status;

        // Tell the owner about the decision (an admin editing their own listing needs no message).
        if (business.OwnerUserId != adminId
            && await users.GetByIdAsync(business.OwnerUserId, ct) is { } owner
            && NotificationFactory.BusinessStatusChanged(owner, business.Name, request.Status) is { } message)
            notifications.Add(message);

        unitOfWork.SetExpectedRowVersion(business, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Admin {AdminId} set business {BusinessId} to {Status}", adminId, id, request.Status);

        return await businesses.GetDetailAsync(id, adminId, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");
    }

    public Task<PagedResult<ActivityLogDto>> GetActivityAsync(ActivityQuery query, CancellationToken ct)
    {
        RequireAdmin();
        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        return activity.SearchAsync(query with
        {
            Page = page,
            PageSize = size,
            Search = query.Search.NullIfBlank(),
            Platform = query.Platform.NullIfBlank()
        }, ct);
    }

    public Task<PagedResult<AdminRatingReportDto>> GetRatingReportsAsync(AdminRatingReportQuery query, CancellationToken ct)
    {
        RequireAdmin();
        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        return engagement.SearchRatingReportsAsync(query with { Page = page, PageSize = size, Search = query.Search.NullIfBlank() }, ct);
    }

    public async Task<AdminRatingReportDto> UpdateRatingReportAsync(string id, AdminUpdateRatingReportRequest request, CancellationToken ct)
    {
        RequireAdmin();
        var report = await engagement.GetRatingReportAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.RatingNotFound, "Rating report not found.");

        unitOfWork.SetExpectedRowVersion(report, request.RowVersion);
        var before = await engagement.SearchRatingReportsAsync(new AdminRatingReportQuery { Page = 1, PageSize = int.MaxValue }, ct);
        var existingDto = before.Items.FirstOrDefault(r => r.Id == id);
        report.Status = request.Status;
        report.ReviewedAt = clock.UtcNow;

        if (request.RemoveRating)
        {
            var rating = await engagement.GetRatingAsync(report.RatingId, ct);
            if (rating is not null)
            {
                engagement.Remove(rating);
                await unitOfWork.SaveChangesAsync(ct);
                await engagement.RecalculateRatingAsync(rating.BusinessId, ct);
            }
            else
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
        }
        else
        {
            await unitOfWork.SaveChangesAsync(ct);
        }

        return existingDto is null
            ? throw new NotFoundException(ErrorCodes.RatingNotFound, "Rating report not found.")
            : existingDto with { Status = request.Status.ToString(), ReviewedAt = report.ReviewedAt, RowVersion = report.RowVersion };
    }

    public Task<PagedResult<AdminBusinessReportDto>> GetBusinessReportsAsync(AdminBusinessReportQuery query, CancellationToken ct)
    {
        RequireAdmin();
        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        return businessReports.SearchAsync(query with
        {
            Page = page,
            PageSize = size,
            Search = query.Search.NullIfBlank()
        }, ct);
    }

    public async Task DeleteBusinessReportAsync(string id, CancellationToken ct)
    {
        RequireAdmin();
        var report = await businessReports.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business report not found.");
        businessReports.Remove(report);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task SetBusinessReportStatusAsync(string id, BusinessReportStatus status, CancellationToken ct)
    {
        RequireAdmin();
        var report = await businessReports.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business report not found.");
        report.Status = status;
        report.ReviewedAt = clock.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task SetReportedBusinessStatusAsync(string reportId, bool isActive, CancellationToken ct)
    {
        RequireAdmin();
        var report = await businessReports.GetByIdAsync(reportId, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business report not found.");
        var business = await businesses.GetByIdAsync(report.BusinessId, ct)
            ?? throw new NotFoundException(ErrorCodes.BusinessNotFound, "Business not found.");
        business.Status = isActive ? BusinessStatus.Approved : BusinessStatus.Disabled;
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<User> LoadUserAsync(string id, CancellationToken ct) =>
        await users.GetByIdAsync(id, ct) ?? throw new NotFoundException(ErrorCodes.UserNotFound, "User not found.");

    private string RequireAdmin()
    {
        if (currentUser.UserId is not { } id)
            throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        if (!currentUser.IsAdmin)
            throw new ForbiddenException(ErrorCodes.AdminRequired, "Administrator access is required.");
        return id;
    }
}

public sealed class AdminAuthService(IAuthService auth, ILogger<AdminAuthService> logger) : IAdminAuthService
{
    private const string AdminDeviceId = "admin-portal";

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct) =>
        await EnsureAdminAsync(await auth.LoginAsync(request with { DeviceId = AdminDeviceId }, ct), ct);

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct) =>
        await EnsureAdminAsync(await auth.RefreshAsync(request with { DeviceId = AdminDeviceId }, ct), ct);

    public Task LogoutAsync(LogoutRequest request, CancellationToken ct) => auth.LogoutAsync(request, ct);

    private async Task<AuthResponse> EnsureAdminAsync(AuthResponse response, CancellationToken ct)
    {
        if (response.User.Role == nameof(UserRole.Admin)) return response;

        // Do not leave a usable session behind for an account that has no business in the portal.
        await auth.LogoutAsync(new LogoutRequest { RefreshToken = response.RefreshToken }, ct);
        logger.LogWarning("Non-admin user {UserId} attempted to use the admin portal", response.User.Id);
        throw new ForbiddenException(ErrorCodes.AdminRequired, "Administrator access is required.");
    }
}

public sealed class DashboardService(
    IDashboardRepository repository,
    IBusinessRepository businesses,
    IUserRepository users,
    ICurrentUser currentUser,
    IClock clock) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(int days, CancellationToken ct)
    {
        if (currentUser.UserId is null)
            throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        if (!currentUser.IsAdmin)
            throw new ForbiddenException(ErrorCodes.AdminRequired, "Administrator access is required.");

        days = Math.Clamp(days, 1, 365);
        var now = clock.UtcNow;
        var to = now.Date.AddDays(1);
        var from = to.AddDays(-days);
        var previousFrom = from.AddDays(-days);

        // The DbContext is not thread-safe, so the queries run one after another.
        var kpis = await repository.GetKpisAsync(previousFrom, from, to, ct);
        var newUsers = await repository.GetDailyCountsAsync(DashboardSeries.NewUsers, from, to, ct);
        var newBusinesses = await repository.GetDailyCountsAsync(DashboardSeries.NewBusinesses, from, to, ct);
        var pageViews = await repository.GetDailyCountsAsync(DashboardSeries.PageViews, from, to, ct);
        var newRatings = await repository.GetDailyCountsAsync(DashboardSeries.NewRatings, from, to, ct);

        var byStatus = await repository.GetBreakdownAsync(DashboardBreakdown.BusinessStatus, from, to, 10, ct);
        var byCategory = await repository.GetBreakdownAsync(DashboardBreakdown.BusinessCategory, from, to, 8, ct);
        var byCountry = await repository.GetBreakdownAsync(DashboardBreakdown.BusinessCountry, from, to, 8, ct);
        var byRole = await repository.GetBreakdownAsync(DashboardBreakdown.UserRole, from, to, 10, ct);
        var byPlatform = await repository.GetBreakdownAsync(DashboardBreakdown.ActivityPlatform, from, to, 8, ct);
        var stars = await repository.GetBreakdownAsync(DashboardBreakdown.RatingStars, from, to, 5, ct);
        var topPages = await repository.GetBreakdownAsync(DashboardBreakdown.TopPages, from, to, 8, ct);

        var topRated = await businesses.SearchAsync(Query(BusinessSort.TopRated, approvedOnly: true), ct);
        var mostLiked = await businesses.SearchAsync(Query(BusinessSort.MostLiked, approvedOnly: true), ct);
        var recentBusinesses = await businesses.SearchAsync(Query(BusinessSort.Newest, approvedOnly: false), ct);
        var recentUsers = await users.SearchAsync(new AdminUserQuery { Page = 1, PageSize = 6 }, ct);

        return new DashboardDto(
            now, days, kpis,
            FillDays(newUsers, from, days), FillDays(newBusinesses, from, days),
            FillDays(pageViews, from, days), FillDays(newRatings, from, days),
            byStatus, byCategory, byCountry, byRole, byPlatform, FillStars(stars), topPages,
            topRated.Items, mostLiked.Items, recentBusinesses.Items, recentUsers.Items);
    }

    private BusinessQuery Query(BusinessSort sort, bool approvedOnly) => new()
    {
        Sort = sort,
        Page = 1,
        PageSize = 5,
        Status = approvedOnly ? BusinessStatus.Approved : null,
        ViewerUserId = currentUser.UserId
    };

    private static IReadOnlyList<DailyCount> FillDays(IReadOnlyList<DailyCount> data, DateTime from, int days)
    {
        var lookup = data.GroupBy(d => d.Date.Date).ToDictionary(g => g.Key, g => g.Sum(x => x.Count));
        return Enumerable.Range(0, days)
            .Select(i => from.AddDays(i))
            .Select(day => new DailyCount(day, lookup.GetValueOrDefault(day)))
            .ToList();
    }

    private static IReadOnlyList<LabelValue> FillStars(IReadOnlyList<LabelValue> data)
    {
        var lookup = data.ToDictionary(d => d.Label, d => d.Value);
        return Enumerable.Range(1, 5)
            .Select(star => new LabelValue(star.ToString(), lookup.GetValueOrDefault(star.ToString())))
            .ToList();
    }
}

public sealed class PageActivityService(
    IPageActivityRepository repository,
    IClock clock,
    ILogger<PageActivityService> logger) : IPageActivityService
{
    public async Task RecordAsync(PageActivityEntry entry, CancellationToken ct)
    {
        try
        {
            var now = clock.UtcNow;
            await repository.AddAsync(new PageActivityLog
            {
                UserId = entry.UserId,
                PageName = entry.PageName.Truncate(100),
                HttpMethod = entry.HttpMethod.Truncate(10),
                Path = entry.Path.Truncate(500),
                QueryString = entry.QueryString?.Truncate(1000),
                DeviceId = entry.DeviceId?.Truncate(100),
                Platform = entry.Platform?.Truncate(30),
                AppLanguage = entry.AppLanguage?.Truncate(10),
                IpAddress = entry.IpAddress?.Truncate(45),
                UserAgent = entry.UserAgent?.Truncate(500),
                AccessedAt = now
            }, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to record page activity for {Page}", entry.PageName);
        }
    }
}
