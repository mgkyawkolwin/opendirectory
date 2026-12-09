using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> SocialLoginAsync(SocialLoginRequest request, CancellationToken ct);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task LogoutAsync(LogoutRequest request, CancellationToken ct);
}

public interface IUserService
{
    Task<UserDto> GetCurrentAsync(CancellationToken ct);
    Task<UserDto> UpdateCurrentAsync(UpdateProfileRequest request, CancellationToken ct);
    Task<UserDto> SubmitVerificationAsync(SubmitVerificationRequest request, CancellationToken ct);
}

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetMineAsync(int page, int pageSize, CancellationToken ct);
    Task<NotificationDto> GetAsync(string id, CancellationToken ct);
    Task<UnreadCountDto> GetUnreadCountAsync(CancellationToken ct);
    Task<NotificationDto> MarkReadAsync(string id, CancellationToken ct);
    Task MarkAllReadAsync(CancellationToken ct);
}

public interface IClaimService
{
    /// <summary>Opens a claim on the business (or returns the caller's existing open claim).</summary>
    Task<ClaimDto> CreateAsync(string businessId, CancellationToken ct);
    Task<PagedResult<ClaimDto>> GetMineAsync(ClaimListRequest request, CancellationToken ct);
    Task<ClaimDto> GetAsync(string id, CancellationToken ct);
    Task<ClaimDto> UpdateAsync(string id, UpdateClaimRequest request, CancellationToken ct);
}

public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct);
    Task<IReadOnlyList<CountryDto>> GetCountriesAsync(CancellationToken ct);
}

public interface ICatalogAdminService
{
    Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(CancellationToken ct);
    Task<AdminCategoryDto> CreateCategoryAsync(AdminCategoryUpsertRequest request, CancellationToken ct);
    Task<AdminCategoryDto> UpdateCategoryAsync(string id, AdminCategoryUpsertRequest request, CancellationToken ct);
    Task DeleteCategoryAsync(string id, CancellationToken ct);

    Task<IReadOnlyList<AdminCountryDto>> GetCountriesAsync(CancellationToken ct);
    Task<AdminCountryDto> CreateCountryAsync(AdminCountryUpsertRequest request, CancellationToken ct);
    Task<AdminCountryDto> UpdateCountryAsync(string id, AdminCountryUpsertRequest request, CancellationToken ct);
    Task DeleteCountryAsync(string id, CancellationToken ct);
}

public interface IBusinessService
{
    Task<PagedResult<BusinessSummaryDto>> SearchAsync(BusinessListRequest request, CancellationToken ct);
    Task<PagedResult<BusinessSummaryDto>> GetMineAsync(BusinessListRequest request, CancellationToken ct);
    Task<PagedResult<BusinessSummaryDto>> GetFavoritesAsync(BusinessListRequest request, CancellationToken ct);
    Task<BusinessDetailDto> GetAsync(string id, CancellationToken ct);
    Task<BusinessDetailDto> CreateAsync(CreateBusinessRequest request, CancellationToken ct);
    Task<BusinessDetailDto> UpdateAsync(string id, UpdateBusinessRequest request, CancellationToken ct);
    Task DeleteAsync(string id, CancellationToken ct);
}

public interface IEngagementService
{
    Task<BusinessEngagementDto> LikeAsync(string businessId, CancellationToken ct);
    Task<BusinessEngagementDto> UnlikeAsync(string businessId, CancellationToken ct);
    Task<BusinessEngagementDto> FavoriteAsync(string businessId, CancellationToken ct);
    Task<BusinessEngagementDto> UnfavoriteAsync(string businessId, CancellationToken ct);
    Task<BusinessEngagementDto> RateAsync(string businessId, RateBusinessRequest request, CancellationToken ct);
    Task<BusinessEngagementDto> RemoveRatingAsync(string businessId, CancellationToken ct);
    Task<PagedResult<RatingDto>> GetRatingsAsync(string businessId, int page, int pageSize, CancellationToken ct);
    Task<RatingReportSubmittedDto> ReportRatingAsync(string ratingId, ReportRatingRequest request, CancellationToken ct);
}

public interface IAdminService
{
    Task<PagedResult<AdminUserDto>> GetUsersAsync(AdminUserQuery query, CancellationToken ct);
    Task<AdminUserDto> GetUserAsync(string id, CancellationToken ct);
    Task<AdminUserDto> CreateUserAsync(AdminCreateUserRequest request, CancellationToken ct);
    Task<AdminUserDto> UpdateUserAsync(string id, AdminUpdateUserRequest request, CancellationToken ct);
    Task ResetUserPasswordAsync(string id, AdminResetPasswordRequest request, CancellationToken ct);
    Task<AdminUserDto> ReviewVerificationAsync(string id, AdminReviewVerificationRequest request, CancellationToken ct);
    Task<PagedResult<ClaimDto>> GetClaimsAsync(ClaimListRequest request, CancellationToken ct);
    Task<ClaimDto> GetClaimAsync(string id, CancellationToken ct);
    Task<ClaimDto> ReviewClaimAsync(string id, AdminReviewClaimRequest request, CancellationToken ct);
    Task<PagedResult<BusinessSummaryDto>> GetBusinessesAsync(AdminBusinessListRequest request, CancellationToken ct);
    Task<BusinessDetailDto> UpdateBusinessStatusAsync(string id, UpdateBusinessStatusRequest request, CancellationToken ct);
    Task<PagedResult<ActivityLogDto>> GetActivityAsync(ActivityQuery query, CancellationToken ct);
    Task<PagedResult<AdminRatingReportDto>> GetRatingReportsAsync(AdminRatingReportQuery query, CancellationToken ct);
    Task<AdminRatingReportDto> UpdateRatingReportAsync(string id, AdminUpdateRatingReportRequest request, CancellationToken ct);
    Task<PagedResult<AdminBusinessReportDto>> GetBusinessReportsAsync(AdminBusinessReportQuery query, CancellationToken ct);
    Task DeleteBusinessReportAsync(string id, CancellationToken ct);
    Task SetBusinessReportStatusAsync(string id, BusinessReportStatus status, CancellationToken ct);
    Task SetReportedBusinessStatusAsync(string id, bool isActive, CancellationToken ct);
}

public interface ISupportService
{
    /// <summary>Stores the contact-form message and notifies the sender in the in-app inbox.</summary>
    Task<SupportMessageSubmittedDto> SubmitAsync(SubmitSupportRequest request, CancellationToken ct);
}

public interface ISupportAdminService
{
    Task<PagedResult<SupportMessageSummaryDto>> GetMessagesAsync(AdminSupportListRequest request, CancellationToken ct);
    /// <summary>Returns the full message and marks it as read if it was unread.</summary>
    Task<SupportMessageDetailDto> OpenMessageAsync(string id, CancellationToken ct);
    /// <summary>Stores the reply and sends it to the user as an in-app message.</summary>
    Task<SupportMessageDetailDto> ReplyAsync(string id, AdminReplySupportRequest request, CancellationToken ct);
}

/// <summary>Authentication for the admin portal: same credentials and tokens, restricted to administrators.</summary>
public interface IAdminAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task LogoutAsync(LogoutRequest request, CancellationToken ct);
}

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(int days, CancellationToken ct);
}

public interface IPageActivityService
{
    /// <summary>Records a page access. Never throws: logging failures must not break the request.</summary>
    Task RecordAsync(Abstractions.PageActivityEntry entry, CancellationToken ct);
}

public interface IBusinessReportService
{
    Task<BusinessReportSubmittedDto> SubmitAsync(string businessId, SubmitBusinessReportRequest request, CancellationToken ct);
}

public interface IBannerService
{
    Task<IReadOnlyList<BannerDto>> GetActiveAsync(CancellationToken ct);
    Task<IReadOnlyList<AdminBannerDto>> GetAllAsync(CancellationToken ct);
    Task<AdminBannerDto> CreateAsync(AdminBannerUpsertRequest request, CancellationToken ct);
    Task<AdminBannerDto> UpdateAsync(string id, AdminBannerUpsertRequest request, CancellationToken ct);
    Task DeleteAsync(string id, CancellationToken ct);
}
