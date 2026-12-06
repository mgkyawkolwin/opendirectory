using OpenDirectory.Domain.Common;
using OpenDirectory.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OpenDirectory.Domain.Entities;

/// <summary>A message a signed-in user sent through the support contact form.</summary>
public class SupportMessage : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }
    public string? Title { get; set; }
    /// <summary>Name the user typed in the form (may differ from the account display name).</summary>
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string Message { get; set; } = string.Empty;
    public SupportMessageStatus Status { get; set; } = SupportMessageStatus.Unread;
    /// <summary>When an admin first opened the message.</summary>
    public DateTime? ReadAt { get; set; }
}

/// <summary>An admin reply to a support message. Each reply is also sent to the user as an in-app message.</summary>
public class SupportReply : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string SupportMessageId { get; set; } = string.Empty;
    public SupportMessage? SupportMessage { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string AdminUserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
