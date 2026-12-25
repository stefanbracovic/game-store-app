namespace GameStore.Engine.DTO;

public sealed class PagedGamesResponse
{
    public IReadOnlyCollection<GameListItemResponse> Games { get; init; } = [];

    public int TotalPages { get; init; }

    public int CurrentPage { get; init; }
}