namespace GameStore.Engine.DTO;

public sealed class GameListItemResponse
{
    public Guid Id { get; init; }

    public string Description { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public decimal Discount { get; init; }

    public int UnitInStock { get; init; }
}