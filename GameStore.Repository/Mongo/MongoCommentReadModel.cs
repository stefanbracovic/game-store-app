namespace GameStore.Repository.Mongo;

public class MongoCommentReadModel
{
    public Guid Id { get; set; }

    public Guid CommentId { get; set; }

    public Guid GameId { get; set; }

    public string GameKey { get; set; } = null!;

    public Guid? ParentCommentId { get; set; }

    public string Name { get; set; } = null!;

    public string Body { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long Version { get; set; } = 1;
}