using OpenDirectory.Domain.Common;
using OpenDirectory.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OpenDirectory.Domain.Entities;

public class Business : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string OwnerUserId { get; set; }
    public User? Owner { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string CategoryId { get; set; }
    public Category? Category { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LocalName { get; set; }
    public string? Description { get; set; }
    public string? Phone { get; set; }
    public string? ViberUrl { get; set; }
    public string? TelegramUrl { get; set; }
    public string? WhatsAppUrl { get; set; }
    public string? LineUrl { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? TiktokUrl { get; set; }
    public string? YoutubeUrl { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string? MapLocationUrl { get; set; }
    public string? BannerImageUrl { get; set; }
    public string? LogoImageUrl { get; set; }
    public List<string> GalleryImageUrls { get; set; } = [];
    public BusinessStatus Status { get; set; } = BusinessStatus.Pending;
    public int LikeCount { get; set; }
    public int FavoriteCount { get; set; }
    public int RatingCount { get; set; }
    public double RatingAvg { get; set; }
}

public class BusinessClaim : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string BusinessId { get; set; }
    public Business? Business { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; }
    public User? User { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;
    public string? Notes { get; set; }
    /// <summary>Optional: the owner's legal name as it appears on the registration documents.</summary>
    public string? LegalName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public List<string> DocumentUrls { get; set; } = [];
    public string? ReviewNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class BusinessLike : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string BusinessId { get; set; }
    public Business? Business { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; }
    public User? User { get; set; }
}

public class BusinessFavorite : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string BusinessId { get; set; }
    public Business? Business { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; }
    public User? User { get; set; }
}

public class BusinessRating : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string BusinessId { get; set; }
    public Business? Business { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; }
    public User? User { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}

public class RatingReport : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string RatingId { get; set; }
    public BusinessRating? Rating { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string ReporterUserId { get; set; }
    public User? Reporter { get; set; }
    public RatingReportStatus Status { get; set; } = RatingReportStatus.Pending;
    public string? Reason { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class BusinessReport : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string BusinessId { get; set; } = string.Empty;
    public Business? Business { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }
    public BusinessReportType ReportType { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Message { get; set; }
    public BusinessReportStatus Status { get; set; } = BusinessReportStatus.Pending;
    public DateTime? ReviewedAt { get; set; }
}

public class BannerEntry : BaseEntity
{
    public string? Title { get; set; }
    public List<string> ImageObjectNames { get; set; } = [];
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}
