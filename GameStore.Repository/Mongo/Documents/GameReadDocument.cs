using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace GameStore.Repository.Mongo.Documents;

public sealed class GameReadDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid GameId { get; set; }

    public string Key { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string NormalizedName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int Discount { get; set; }

    public int UnitInStock { get; set; }

    public PublisherReadDocument Publisher { get; set; } = new();

    public List<GenreReadDocument> Genres { get; set; } = [];

    public List<PlatformReadDocument> Platforms { get; set; } = [];

    public int ViewsCount { get; set; }

    public int CommentsCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime LastSyncedAt { get; set; }

    public long Version { get; set; }
}