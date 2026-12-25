using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace GameStore.Repository.Mongo.Documents;

public class GameCommentReadDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid CommentId { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid GameId { get; set; }

    public string GameKey { get; set; } = null!;

    [BsonRepresentation(BsonType.String)]
    public Guid? ParentCommentId { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid? QuotedCommentId { get; set; }

    public string Name { get; set; } = null!;

    public string Body { get; set; } = null!;

    public string? Action { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public long Version { get; set; }
}