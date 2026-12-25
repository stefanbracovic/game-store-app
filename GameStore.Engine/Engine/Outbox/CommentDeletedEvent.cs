namespace GameStore.Engine.Engine.Outbox;

public sealed class CommentDeletedEvent
{
    public Guid EventId { get; set; }

    public Guid CommentId { get; set; }

    public Guid GameId { get; set; }

    public DateTime DeletedAtUtc { get; set; }

    public long Version { get; set; }
}