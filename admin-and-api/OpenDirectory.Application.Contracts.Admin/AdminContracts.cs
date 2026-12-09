using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Application.Contracts.Admin;

public sealed record AdminUserDto(
    string Id,
    string Email,
    string DisplayName,
    string? AvatarUrl,
    string Role,
    string PreferredLanguage,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    int RowVersion,
    string? Username = null,
    string? Phone = null,
    string? Address = null,
    string VerificationStatus = "Unverified",
    string? VerificationNote = null,
    string? IdFrontImageUrl = null,
    string? IdBackImageUrl = null,
    string? State = null,
    string? City = null,
    string? CountryCode = null,
    DateTime? UpdatedAt = null);

public sealed record AdminReviewVerificationRequest
{
    /// <summary>Verified or Rejected.</summary>
    public VerificationStatus Status { get; init; }
    public string? Note { get; init; }
    public int RowVersion { get; init; }
}

public sealed record AdminReviewClaimRequest
{
    /// <summary>Approved or Rejected.</summary>
    public ClaimStatus Status { get; init; }
    public string? ReviewNote { get; init; }
    public int RowVersion { get; init; }
}

public sealed record AdminSupportListRequest
{
    public string? Search { get; init; }
    public SupportMessageStatus? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// <summary>List row. The message body is only sent by the detail call, so opening a row is what reads it.</summary>
public sealed record SupportMessageSummaryDto(
    string Id,
    string UserId,
    string UserDisplayName,
    string? Title,
    string Name,
    string? Email,
    string Status,
    DateTime CreatedAt,
    DateTime? ReadAt);

public sealed record SupportMessageDetailDto(
    string Id,
    string UserId,
    string UserDisplayName,
    string UserEmail,
    string? Title,
    string Name,
    string? Phone,
    string? Email,
    string Message,
    string Status,
    DateTime CreatedAt,
    DateTime? ReadAt,
    IReadOnlyList<SupportReplyDto> Replies);

public sealed record SupportReplyDto(string Id, string Message, DateTime CreatedAt);

public sealed record AdminReplySupportRequest
{
    public string Message { get; init; } = string.Empty;
}

public sealed record AdminUserQuery
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
    public UserRole? Role { get; init; }
    public VerificationStatus? Verification { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record AdminUpdateUserRequest
{
    public string? DisplayName { get; init; }
    public bool? IsActive { get; init; }
    public UserRole? Role { get; init; }
    public int RowVersion { get; init; }
}

public sealed record UpdateBusinessStatusRequest
{
    public BusinessStatus Status { get; init; }
    public int RowVersion { get; init; }
}

/// <summary>Admin listing request (may filter by status).</summary>
public sealed record AdminBusinessListRequest
{
    public string? Search { get; init; }
    public BusinessStatus? Status { get; init; }
    public string? CategoryId { get; init; }
    public string? CountryCode { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record AdminCreateUserRequest
{
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public UserRole Role { get; init; } = UserRole.User;
    public string PreferredLanguage { get; init; } = "en";
}

public sealed record AdminResetPasswordRequest
{
    public string NewPassword { get; init; } = string.Empty;
}

/// <summary>Category row as the admin sees it (inactive rows included).</summary>
public sealed record AdminCategoryDto(
    string Id,
    string NameEn,
    string NameMy,
    string? Icon,
    int SortOrder,
    bool IsActive,
    int RowVersion,
    DateTime? UpdatedAt);

/// <summary>Create or update body. RowVersion is the version the admin last saw; it is ignored on create.</summary>
public sealed record AdminCategoryUpsertRequest
{
    public string NameEn { get; init; } = string.Empty;
    public string NameMy { get; init; } = string.Empty;
    public string? Icon { get; init; }
    public int SortOrder { get; init; }
    public bool IsActive { get; init; } = true;
    public int RowVersion { get; init; }
}

/// <summary>Country row as the admin sees it (inactive rows included).</summary>
public sealed record AdminCountryDto(
    string Id,
    string Code,
    string NameEn,
    string NameMy,
    bool IsActive,
    int RowVersion,
    DateTime? UpdatedAt);

/// <summary>Create or update body. Code is fixed after creation; RowVersion is ignored on create.</summary>
public sealed record AdminCountryUpsertRequest
{
    public string Code { get; init; } = string.Empty;
    public string NameEn { get; init; } = string.Empty;
    public string NameMy { get; init; } = string.Empty;
    public bool IsActive { get; init; } = true;
    public int RowVersion { get; init; }
}

public sealed record ActivityQuery
{
    public string? Search { get; init; }
    public string? Platform { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record ActivityLogDto(
    string Id,
    string? UserId,
    string? UserEmail,
    string PageName,
    string HttpMethod,
    string Path,
    string? DeviceId,
    string? Platform,
    string? AppLanguage,
    string? IpAddress,
    DateTime AccessedAt);

public sealed record DailyCount(DateTime Date, int Count);

public sealed record LabelValue(string Label, int Value);

public sealed record DashboardKpis(
    int TotalUsers,
    int ActiveUsers,
    int NewUsers,
    int NewUsersPrevious,
    int TotalBusinesses,
    int PendingBusinesses,
    int NewBusinesses,
    int NewBusinessesPrevious,
    int TotalLikes,
    int TotalFavorites,
    int TotalRatings,
    double AverageRating,
    int PageViews,
    int PageViewsPrevious,
    int ActiveVisitors,
    int UniqueDevices);

/// <summary>Version of the Admin Host build, shown in the portal side menu.</summary>
public sealed record AppVersionDto(string Version);

public sealed record DashboardDto(
    DateTime GeneratedAt,
    int Days,
    DashboardKpis Kpis,
    IReadOnlyList<DailyCount> NewUsers,
    IReadOnlyList<DailyCount> NewBusinesses,
    IReadOnlyList<DailyCount> PageViews,
    IReadOnlyList<DailyCount> NewRatings,
    IReadOnlyList<LabelValue> BusinessesByStatus,
    IReadOnlyList<LabelValue> BusinessesByCategory,
    IReadOnlyList<LabelValue> BusinessesByCountry,
    IReadOnlyList<LabelValue> UsersByRole,
    IReadOnlyList<LabelValue> ActivityByPlatform,
    IReadOnlyList<LabelValue> RatingDistribution,
    IReadOnlyList<LabelValue> TopPages,
    IReadOnlyList<BusinessSummaryDto> TopRated,
    IReadOnlyList<BusinessSummaryDto> MostLiked,
    IReadOnlyList<BusinessSummaryDto> RecentBusinesses,
    IReadOnlyList<AdminUserDto> RecentUsers);

public sealed record AdminRatingReportQuery
{
    public RatingReportStatus? Status { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record AdminRatingReportDto(
    string Id,
    string RatingId,
    string BusinessId,
    string BusinessName,
    string RatingUserId,
    string RatingUserDisplayName,
    int Rating,
    string? Comment,
    string ReporterUserId,
    string ReporterDisplayName,
    string? Reason,
    string Status,
    DateTime CreatedAt,
    DateTime? ReviewedAt,
    int RowVersion);

public sealed record AdminUpdateRatingReportRequest
{
    public RatingReportStatus Status { get; init; }
    public bool RemoveRating { get; init; }
    public int RowVersion { get; init; }
}

public sealed record AdminBusinessReportQuery
{
    public string? Search { get; init; }
    public BusinessReportStatus? Status { get; init; }
    public BusinessReportType? ReportType { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record AdminBusinessReportDto(
    string Id,
    string BusinessId,
    string BusinessName,
    string BusinessStatus,
    string UserId,
    string UserDisplayName,
    string ReportType,
    string? Name,
    string? Email,
    string? Phone,
    string? Message,
    string Status,
    DateTime CreatedAt,
    DateTime? ReviewedAt,
    int RowVersion);

public sealed record AdminBannerDto(string Id, string? Title, List<string> ImageUrls, bool IsActive, int SortOrder, int RowVersion, DateTime? UpdatedAt);

public sealed record AdminBannerUpsertRequest
{
    public string? Title { get; init; }
    public List<string> ImageObjectNames { get; init; } = [];
    public bool IsActive { get; init; } = true;
    public int SortOrder { get; init; }
    public int RowVersion { get; init; }
}
