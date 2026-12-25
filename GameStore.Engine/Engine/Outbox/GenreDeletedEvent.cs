namespace GameStore.Engine.Engine.Outbox;

public class GenreDeletedEvent
{
    public Guid EventId { get; set; }

    public Guid GenreId { get; set; }

    public DateTime DeletedAtUtc { get; set; }

    public long Version { get; set; }
}