using OpenDirectory.Domain.Common;
using OpenDirectory.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OpenDirectory.Domain.Entities;

/// <summary>In-app message for a single user.</summary>
public class Notification : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; }
    public User? User { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    /// <summary>Free text shown with the message, e.g. the reason a request was rejected.</summary>
    public string? Reason { get; set; }
    public bool IsRead { get; set; }
}
