namespace GameStore.Engine.Engine.Outbox;

public class GameUpdatedEvent
{
    public Guid EventId { get; set; }

    public Guid GameId { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int Discount { get; set; }

    public int UnitInStock { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public long Version { get; set; }
}