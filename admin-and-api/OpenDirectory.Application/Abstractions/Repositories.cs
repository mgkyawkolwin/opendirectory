using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Queries;

namespace OpenDirectory.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string id, CancellationToken ct);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct);
    Task<User?> GetByExternalLoginAsync(ExternalProvider provider, string providerKey, CancellationToken ct);
    void Add(User user);
    void AddExternalLogin(UserExternalLogin login);
    Task<PagedResult<AdminUserDto>> SearchAsync(AdminUserQuery query, CancellationToken ct);
}

public interface INotificationRepository
{
    void Add(Notification notification);
    Task<Notification?> GetByIdAsync(string id, string userId, CancellationToken ct);
    Task<IReadOnlyList<Notification>> GetUnreadAsync(string userId, CancellationToken ct);
    Task<int> CountUnreadAsync(string userId, CancellationToken ct);
    Task<PagedResult<NotificationDto>> SearchAsync(string userId, int page, int pageSize, CancellationToken ct);
}

public interface IClaimRepository
{
    Task<BusinessClaim?> GetByIdAsync(string id, CancellationToken ct);
    Task<BusinessClaim?> FindPendingAsync(string businessId, string userId, CancellationToken ct);
    Task<IReadOnlyList<BusinessClaim>> GetPendingForBusinessAsync(string businessId, CancellationToken ct);
    void Add(BusinessClaim claim);
    Task<ClaimDto?> GetDtoAsync(string id, CancellationToken ct);
    Task<PagedResult<ClaimDto>> SearchAsync(ClaimQuery query, CancellationToken ct);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string hash, CancellationToken ct);
    void Add(RefreshToken token);
    Task RevokeAllForUserAsync(string userId, DateTime revokedAt, CancellationToken ct);
}

public interface ICatalogRepository
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct);
    Task<IReadOnlyList<CountryDto>> GetCountriesAsync(CancellationToken ct);
    Task<bool> CategoryExistsAsync(string id, CancellationToken ct);
    Task<bool> CountryExistsAsync(string code, CancellationToken ct);
}

public interface IBusinessRepository
{
    Task<Business?> GetByIdAsync(string id, CancellationToken ct);
    void Add(Business business);
    void Remove(Business business);
    Task<PagedResult<BusinessSummaryDto>> SearchAsync(BusinessQuery query, CancellationToken ct);
    Task<BusinessDetailDto?> GetDetailAsync(string id, string? viewerUserId, CancellationToken ct);
}

public interface IEngagementRepository
{
    Task<BusinessLike?> FindLikeAsync(string businessId, string userId, CancellationToken ct);
    Task<BusinessFavorite?> FindFavoriteAsync(string businessId, string userId, CancellationToken ct);
    Task<BusinessRating?> FindRatingAsync(string businessId, string userId, CancellationToken ct);
    void Add(BusinessLike like);
    void Add(BusinessFavorite favorite);
    void Add(BusinessRating rating);
    void Remove(BusinessLike like);
    void Remove(BusinessFavorite favorite);
    void Remove(BusinessRating rating);

    /// <summary>Atomically adjusts the denormalised like counter (no row-version bump).</summary>
    Task AdjustLikeCountAsync(string businessId, int delta, CancellationToken ct);
    Task AdjustFavoriteCountAsync(string businessId, int delta, CancellationToken ct);

    /// <summary>Recomputes rating_count / rating_avg from persisted ratings.</summary>
    Task RecalculateRatingAsync(string businessId, CancellationToken ct);

    Task<BusinessEngagementDto?> GetEngagementAsync(string businessId, string? userId, CancellationToken ct);
    Task<PagedResult<RatingDto>> GetRatingsAsync(string businessId, int page, int pageSize, CancellationToken ct);
}

public sealed record PageActivityEntry(
    string? UserId,
    string PageName,
    string HttpMethod,
    string Path,
    string? QueryString,
    string? DeviceId,
    string? Platform,
    string? AppLanguage,
    string? IpAddress,
    string? UserAgent);

public interface IPageActivityRepository
{
    /// <summary>Persists the entry using its own unit of work so it never interferes with request transactions.</summary>
    Task AddAsync(PageActivityLog log, CancellationToken ct);

    Task<PagedResult<ActivityLogDto>> SearchAsync(ActivityQuery query, CancellationToken ct);
}

public enum DashboardSeries
{
    NewUsers,
    NewBusinesses,
    PageViews,
    NewRatings
}

public enum DashboardBreakdown
{
    BusinessStatus,
    BusinessCategory,
    BusinessCountry,
    UserRole,
    ActivityPlatform,
    RatingStars,
    TopPages
}

/// <summary>Read-only aggregate queries that feed the admin dashboard.</summary>
public interface IDashboardRepository
{
    /// <summary>Current period is [from, to); the previous period is [previousFrom, from).</summary>
    Task<DashboardKpis> GetKpisAsync(DateTime previousFrom, DateTime from, DateTime to, CancellationToken ct);

    /// <summary>Counts per UTC day for [from, to); days without data are omitted.</summary>
    Task<IReadOnlyList<DailyCount>> GetDailyCountsAsync(DashboardSeries series, DateTime from, DateTime to, CancellationToken ct);

    /// <summary>Activity based breakdowns honour [from, to); the others describe the current totals.</summary>
    Task<IReadOnlyList<LabelValue>> GetBreakdownAsync(DashboardBreakdown breakdown, DateTime from, DateTime to, int limit, CancellationToken ct);
}
