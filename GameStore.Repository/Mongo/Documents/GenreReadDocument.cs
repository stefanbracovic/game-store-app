using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace GameStore.Repository.Mongo.Documents;

public sealed class GenreReadDocument
{
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;
}