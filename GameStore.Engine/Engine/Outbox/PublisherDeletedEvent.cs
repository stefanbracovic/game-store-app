namespace GameStore.Engine.Engine.Outbox;

public sealed class PublisherDeletedEvent
{
    public Guid EventId { get; set; }

    public Guid PublisherId { get; set; }

    public DateTime DeletedAtUtc { get; set; }

    public long Version { get; set; }
}