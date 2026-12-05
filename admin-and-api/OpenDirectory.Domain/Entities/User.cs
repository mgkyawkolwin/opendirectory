using OpenDirectory.Domain.Common;
using OpenDirectory.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OpenDirectory.Domain.Entities;

public class User : BaseEntity
{
    /// <summary>Lower-case sign-in name. Null only for accounts created before usernames existed.</summary>
    public string? Username { get; set; }
    /// <summary>Empty when the user has not provided an email address.</summary>
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? State { get; set; }
    public string? City { get; set; }
    public string? CountryCode { get; set; }
    public string? AvatarUrl { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Unverified;
    public string? IdFrontImageUrl { get; set; }
    public string? IdBackImageUrl { get; set; }
    public string? VerificationNote { get; set; }
    public UserRole Role { get; set; } = UserRole.User;
    public string PreferredLanguage { get; set; } = "en";
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
}

public class UserExternalLogin : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; }
    public User? User { get; set; }
    public ExternalProvider Provider { get; set; }
    public string ProviderKey { get; set; } = string.Empty;
}

public class RefreshToken : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; }
    public User? User { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? DeviceId { get; set; }
}
