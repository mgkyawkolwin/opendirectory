using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OpenDirectory.Domain.Common;

/// <summary>Base class for all persisted entities: ObjectId key, audit timestamps and optimistic concurrency token.</summary>
public abstract class BaseEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Optimistic concurrency token; incremented by the data layer on every update.</summary>
    public int RowVersion { get; set; } = 1;
}
