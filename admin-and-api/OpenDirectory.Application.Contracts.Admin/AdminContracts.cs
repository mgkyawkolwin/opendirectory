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
