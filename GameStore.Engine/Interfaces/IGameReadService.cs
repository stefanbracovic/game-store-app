using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IGameReadService
{
    Task<PagedGamesResponse> GetGamesAsync(
        GameFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<GameDto?> GetByKeyAsync(
        string key,
        CancellationToken cancellationToken = default);

    Task<GameDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<List<GenreDto>> GetGenresByGameKeyAsync(
        string key,
        CancellationToken cancellationToken = default);

    Task<List<PlatformDto>> GetPlatformsByGameKeyAsync(
        string key,
        CancellationToken cancellationToken = default);
}