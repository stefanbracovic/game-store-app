namespace GameStore.Engine.Engine.Outbox;

public class GenreUpdatedEvent
{
    public Guid EventId { get; set; }

    public Guid GenreId { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid? ParentGenreId { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public long Version { get; set; }
}