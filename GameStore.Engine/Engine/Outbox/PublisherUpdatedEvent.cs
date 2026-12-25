namespace GameStore.Engine.Engine.Outbox;

public sealed class PublisherUpdatedEvent
{
    public Guid EventId { get; set; }

    public Guid PublisherId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string HomePage { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; }

    public long Version { get; set; }
}