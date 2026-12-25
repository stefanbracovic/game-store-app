namespace GameStore.Engine.Engine.Outbox;

public class GameViewedEvent
{
    public Guid EventId { get; set; }

    public Guid GameId { get; set; }

    public string Key { get; set; } = string.Empty;

    public int ViewsCount { get; set; }

    public DateTime ViewedAtUtc { get; set; }

    public long Version { get; set; }
}