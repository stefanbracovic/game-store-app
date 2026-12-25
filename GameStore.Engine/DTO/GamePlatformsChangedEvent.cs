namespace GameStore.Engine.DTO;

public sealed class GamePlatformsChangedEvent
{
    public Guid EventId { get; set; }

    public Guid GameId { get; set; }

    public List<PlatformItem> Platforms { get; set; } = [];

    public DateTime ChangedAtUtc { get; set; }

    public long Version { get; set; }

    public sealed class PlatformItem
    {
        public Guid Id { get; set; }

        public string Type { get; set; } = string.Empty;
    }
}