using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace GameStore.Repository.Mongo.Documents;

public sealed class PublisherReadDocument
{
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    public string CompanyName { get; set; } = null!;
}