using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IGameEngine
{
    Task<GameDto?> GetByIdAsync(Guid id);

    Task<GameDto?> GetByKeyAsync(string key);

    Task<List<PlatformDto>> GetPlatformsByGameKeyAsync(string key);

    Task<List<GenreDto>> GetGenresByGameKeyAsync(string key);

    Task<List<GameDto>> GetGamesByGenreIdAsync(Guid genreId);

    Task<List<GameDto>> GetGamesByPlatformIdAsync(Guid platformId);

    Task<GameDto> CreateAsync(CreateGameDto input);

    Task<bool> DeleteByKeyAsync(string key);

    Task<GameDto> UpdateGameAsync(UpdateGameDto dto);

    Task<int> GetTotalGamesCountAsync();

    Task<List<GameDto>> GetDeletedGamesAsync();

    Task<bool> PublisherExistsAsync(Guid publisherId);

    Task<bool> GenresExistAsync(IEnumerable<Guid> genreIds);

    Task<bool> PlatformsExistAsync(IEnumerable<Guid> platformIds);

    Task<IEnumerable<string>> GetPaginationOptionsAsync();

    Task<IEnumerable<string>> GetSortingOptionsAsync();

    Task<IEnumerable<string>> GetPublishDateOptionsAsync();

    Task<PagedGamesResponse> GetGamesAsync(
        GameFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<(byte[] Bytes, string ContentType)?> GetImageByKeyAsync(
    string key,
    CancellationToken cancellationToken = default);

    Task IncrementViewAsync(Guid id, CancellationToken cancellationToken = default);

    Task IncrementViewByKeyAsync(string key, CancellationToken cancellationToken = default);
}