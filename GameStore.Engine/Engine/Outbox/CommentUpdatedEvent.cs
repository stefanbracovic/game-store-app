namespace GameStore.Engine.Engine.Outbox;

public sealed class CommentUpdatedEvent
{
    public Guid EventId { get; set; }

    public Guid CommentId { get; set; }

    public Guid GameId { get; set; }

    public string GameKey { get; set; } = string.Empty;

    public Guid? ParentCommentId { get; set; }

    public Guid? QuotedCommentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? Action { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public long Version { get; set; }
}