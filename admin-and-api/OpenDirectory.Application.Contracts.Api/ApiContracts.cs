using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Application.Contracts.Api;

public sealed record RegisterRequest
{
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Address { get; init; }
    public string? State { get; init; }
    public string? City { get; init; }
    public string? CountryCode { get; init; }
    public string? AvatarUrl { get; init; }
    public string? PreferredLanguage { get; init; }
    public string? DeviceId { get; init; }
}

public sealed record LoginRequest
{
    /// <summary>User name (or, for older accounts, the email address).</summary>
    public string? Username { get; init; }
    /// <summary>Legacy alias of <see cref="Username"/>; the sign-in name may also be an email address.</summary>
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string? DeviceId { get; init; }
}

public sealed record SocialLoginRequest
{
    /// <summary>"Google" (id token) or "Facebook" (access token).</summary>
    public string Provider { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
    public string? PreferredLanguage { get; init; }
    public string? DeviceId { get; init; }
}

public sealed record RefreshRequest
{
    public string RefreshToken { get; init; } = string.Empty;
    public string? DeviceId { get; init; }
}

public sealed record LogoutRequest
{
    public string RefreshToken { get; init; } = string.Empty;
}

public sealed record AuthResponse(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt, UserDto User);

public sealed record UserDto(
    string Id,
    string Email,
    string DisplayName,
    string? AvatarUrl,
    string Role,
    string PreferredLanguage,
    bool IsActive,
    int RowVersion,
    string? Username = null,
    string? Phone = null,
    string? Address = null,
    string VerificationStatus = "Unverified",
    string? VerificationNote = null,
    string? State = null,
    string? City = null,
    string? CountryCode = null);

public sealed record UpdateProfileRequest
{
    public string DisplayName { get; init; } = string.Empty;
    public string? AvatarUrl { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Address { get; init; }
    public string? State { get; init; }
    public string? City { get; init; }
    public string? CountryCode { get; init; }
    public string PreferredLanguage { get; init; } = "en";
    public int RowVersion { get; init; }
}

/// <summary>Asks for the account to be verified: ID photos plus at least one way to reach the user.</summary>
public sealed record SubmitVerificationRequest
{
    public string IdFrontImageUrl { get; init; } = string.Empty;
    public string IdBackImageUrl { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? Email { get; init; }
}

public sealed record CategoryDto(string Id, string NameEn, string NameMy, string? Icon);

public sealed record CountryDto(string Id, string Code, string NameEn, string NameMy);

public sealed record BusinessSummaryDto(
    string Id,
    string Name,
    string? LocalName,
    string CategoryId,
    string CategoryNameEn,
    string CategoryNameMy,
    string? City,
    string CountryCode,
    string? BannerImageUrl,
    string? LogoImageUrl,
    double RatingAvg,
    int RatingCount,
    int LikeCount,
    string Status,
    bool IsLiked,
    bool IsFavorite);

public sealed record BusinessDetailDto(
    string Id,
    string OwnerUserId,
    string Name,
    string? LocalName,
    string CategoryId,
    string CategoryNameEn,
    string CategoryNameMy,
    string? Description,
    string? Phone,
    string? ViberUrl,
    string? TelegramUrl,
    string? WhatsAppUrl,
    string? LineUrl,
    string? Email,
    string? Website,
    string? FacebookUrl,
    string? InstagramUrl,
    string? TiktokUrl,
    string? YoutubeUrl,
    string? Address,
    string? City,
    string? State,
    string CountryCode,
    string? MapLocationUrl,
    string? BannerImageUrl,
    string? LogoImageUrl,
    List<string> GalleryImageUrls,
    string Status,
    int LikeCount,
    int FavoriteCount,
    int RatingCount,
    double RatingAvg,
    bool IsLiked,
    bool IsFavorite,
    int? MyRating,
    string? MyComment,
    DateTime CreatedAt,
    int RowVersion);

public abstract record BusinessInput
{
    public string Name { get; init; } = string.Empty;
    public string? LocalName { get; init; }
    public string CategoryId { get; init; }
    public string? Description { get; init; }
    public string? Phone { get; init; }
    public string? ViberUrl { get; init; }
    public string? TelegramUrl { get; init; }
    public string? WhatsAppUrl { get; init; }
    public string? LineUrl { get; init; }
    public string? Email { get; init; }
    public string? Website { get; init; }
    public string? FacebookUrl { get; init; }
    public string? InstagramUrl { get; init; }
    public string? TiktokUrl { get; init; }
    public string? YoutubeUrl { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string CountryCode { get; init; } = string.Empty;
    public string? MapLocationUrl { get; init; }
    public string? BannerImageUrl { get; init; }
    public string? LogoImageUrl { get; init; }
    public List<string>? GalleryImageUrls { get; init; }
}

public sealed record CreateBusinessRequest : BusinessInput;

public sealed record UpdateBusinessRequest : BusinessInput
{
    public int RowVersion { get; init; }
}

public enum BusinessSort
{
    Newest,
    TopRated,
    MostLiked,
    Name
}

/// <summary>Query as received from the API for public/own/favorite listings.</summary>
public sealed record BusinessListRequest
{
    public string? Search { get; init; }
    public string? CategoryId { get; init; }
    public string? CountryCode { get; init; }
    public string? City { get; init; }
    public double? MinRating { get; init; }
    public BusinessSort Sort { get; init; } = BusinessSort.Newest;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record RateBusinessRequest
{
    public int Rating { get; init; }
    public string? Comment { get; init; }
}

public sealed record RatingDto(
    string Id,
    string UserId,
    string UserDisplayName,
    string? UserAvatarUrl,
    int Rating,
    string? Comment,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record BusinessEngagementDto(
    int LikeCount,
    int FavoriteCount,
    int RatingCount,
    double RatingAvg,
    bool IsLiked,
    bool IsFavorite,
    int? MyRating,
    string? MyComment);

public enum BusinessMediaKind
{
    Banner,
    Logo,
    Gallery,
    Avatar,
    IdDocument,
    ClaimDocument
}

public sealed record BusinessMediaUploadResponse(string ObjectName, string SignedUrl);

public sealed record NotificationDto(
    string Id,
    string Type,
    string Title,
    string Message,
    string? Reason,
    bool IsRead,
    DateTime CreatedAt);

public sealed record UnreadCountDto(int Count);

/// <summary>Contact form sent from the mobile app (requires sign-in so the reply can reach the user's inbox).</summary>
public sealed record SubmitSupportRequest
{
    public string? Title { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string Message { get; init; } = string.Empty;
}

public sealed record SupportMessageSubmittedDto(string Id, DateTime CreatedAt);

public sealed record ClaimDto(
    string Id,
    string BusinessId,
    string BusinessName,
    string? BusinessLogoImageUrl,
    string UserId,
    string UserDisplayName,
    string UserEmail,
    string Status,
    string? Notes,
    List<string> DocumentUrls,
    string? ReviewNote,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ReviewedAt,
    int RowVersion,
    string? LegalName = null,
    string? ContactPhone = null,
    string? ContactEmail = null,
    /// <summary>True when an open claim by the same user already existed, so no new claim was made.</summary>
    bool AlreadyExisted = false);

public sealed record UpdateClaimRequest
{
    public string? Notes { get; init; }
    public string? LegalName { get; init; }
    public string? ContactPhone { get; init; }
    public string? ContactEmail { get; init; }
    public List<string>? DocumentUrls { get; init; }
    public int RowVersion { get; init; }
}

public sealed record ClaimListRequest
{
    public string? Search { get; init; }
    public ClaimStatus? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record MapLinkPreviewResponse(string? ImageUrl);

public sealed record ReportRatingRequest
{
    public string? Reason { get; init; }
}

public sealed record RatingReportSubmittedDto(string Id, string Status);

public sealed record SubmitBusinessReportRequest
{
    public BusinessReportType ReportType { get; init; }
    public string? Name { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Message { get; init; }
}

public sealed record BusinessReportSubmittedDto(string Id, DateTime CreatedAt);

public sealed record BannerDto(string Id, string? Title, List<string> ImageUrls, int SortOrder);
