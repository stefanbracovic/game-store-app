namespace GameStore.Engine.Engine.Outbox;

public class PlatformDeletedEvent
{
    public Guid EventId { get; set; }

    public Guid PlatformId { get; set; }

    public DateTime DeletedAtUtc { get; set; }

    public long Version { get; set; }
}