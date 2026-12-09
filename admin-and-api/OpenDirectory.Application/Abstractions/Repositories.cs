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
    Task<PagedResult<Notification>> SearchAsync(string userId, int page, int pageSize, CancellationToken ct);
}

public interface ISupportMessageRepository
{
    void Add(SupportMessage message);
    void AddReply(SupportReply reply);
    /// <summary>Tracked, with the sender loaded (needed to change the status).</summary>
    Task<SupportMessage?> GetByIdAsync(string id, CancellationToken ct);
    Task<IReadOnlyList<SupportReply>> GetRepliesAsync(string messageId, CancellationToken ct);
    Task<PagedResult<SupportMessage>> SearchAsync(string? search, SupportMessageStatus? status, int page, int pageSize, CancellationToken ct);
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

/// <summary>Admin-side catalog access: includes inactive rows and the usage checks that guard deletes.</summary>
public interface ICatalogAdminRepository
{
    Task<IReadOnlyList<AdminCategoryDto>> ListCategoriesAsync(CancellationToken ct);

    /// <summary>Tracked, so the change is saved with the row-version check.</summary>
    Task<Category?> GetCategoryAsync(string id, CancellationToken ct);
    Task<bool> CategoryNameTakenAsync(string nameEn, string? exceptId, CancellationToken ct);
    Task<bool> CategoryInUseAsync(string id, CancellationToken ct);
    void AddCategory(Category category);
    void RemoveCategory(Category category);

    Task<IReadOnlyList<AdminCountryDto>> ListCountriesAsync(CancellationToken ct);

    /// <summary>Tracked, so the change is saved with the row-version check.</summary>
    Task<Country?> GetCountryAsync(string id, CancellationToken ct);
    Task<bool> CountryCodeTakenAsync(string code, CancellationToken ct);

    /// <summary>True when a business or a user still stores the country code.</summary>
    Task<bool> CountryInUseAsync(string code, CancellationToken ct);
    void AddCountry(Country country);
    void RemoveCountry(Country country);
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
    Task<BusinessRating?> GetRatingAsync(string ratingId, CancellationToken ct);
    Task<RatingReport?> FindRatingReportAsync(string ratingId, string reporterUserId, CancellationToken ct);
    Task<RatingReport?> GetRatingReportAsync(string id, CancellationToken ct);
    void Add(RatingReport report);
    Task<PagedResult<AdminRatingReportDto>> SearchRatingReportsAsync(AdminRatingReportQuery query, CancellationToken ct);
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

public interface IBusinessReportRepository
{
    void Add(BusinessReport report);
    Task<BusinessReport?> GetByIdAsync(string id, CancellationToken ct);
    void Remove(BusinessReport report);
    Task<PagedResult<AdminBusinessReportDto>> SearchAsync(AdminBusinessReportQuery query, CancellationToken ct);
}

public interface IBannerRepository
{
    Task<IReadOnlyList<BannerDto>> GetActiveAsync(CancellationToken ct);
    Task<IReadOnlyList<AdminBannerDto>> GetAllAsync(CancellationToken ct);
    Task<BannerEntry?> GetByIdAsync(string id, CancellationToken ct);
    void Add(BannerEntry entry);
    void Remove(BannerEntry entry);
}
