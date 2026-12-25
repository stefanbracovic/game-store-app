namespace GameStore.Engine.Engine.Outbox;

public class PlatformCreatedEvent
{
    public Guid EventId { get; set; }

    public Guid PlatformId { get; set; }

    public string Type { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public long Version { get; set; }
}