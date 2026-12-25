namespace GameStore.Engine.DTO;

public sealed class GameGenresChangedEvent
{
    public Guid EventId { get; set; }

    public Guid GameId { get; set; }

    public List<GenreItem> Genres { get; set; } = [];

    public DateTime ChangedAtUtc { get; set; }

    public long Version { get; set; }

    public sealed class GenreItem
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}