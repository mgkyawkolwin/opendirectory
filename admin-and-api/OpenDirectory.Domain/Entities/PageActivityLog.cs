using OpenDirectory.Domain.Common;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OpenDirectory.Domain.Entities;

public class PageActivityLog : BaseEntity
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string? UserId { get; set; }
    public string PageName { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? QueryString { get; set; }
    public string? DeviceId { get; set; }
    public string? Platform { get; set; }
    public string? AppLanguage { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime AccessedAt { get; set; }
}
