namespace GameStore.Engine.Engine.Outbox;

public class GameDeletedEvent
{
    public Guid EventId { get; set; }

    public Guid GameId { get; set; }

    public string Key { get; set; } = string.Empty;

    public DateTime DeletedAtUtc { get; set; }

    public long Version { get; set; }
}