using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace GameStore.Repository.Mongo.Documents;

public sealed class PlatformReadDocument
{
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    public string Type { get; set; } = null!;
}