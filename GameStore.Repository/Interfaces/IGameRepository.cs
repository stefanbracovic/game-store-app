using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface IGameRepository
{
    Task<Game?> GetByIdAsync(Guid id);

    Task<Game?> GetByKeyAsync(string key);

    Task<IEnumerable<Game>> GetAllGamesAsync();

    Task<Game?> GetByIdWithRelationsAsync(Guid id);

    Task<IEnumerable<Platform>> GetPlatformsByGameKeyAsync(string key);

    Task<IEnumerable<Genre>> GetGenresByGameKeyAsync(string key);

    Task<IEnumerable<Game>> GetGamesByGenreIdAsync(Guid genreId);

    Task<IEnumerable<Game>> GetGamesByPlatformIdAsync(Guid platformId);

    Task<IEnumerable<Game>> GetGamesByPublisherNameAsync(string publisherName);

    Task AddAsync(Game game);

    Task<bool> DeleteByKeyAsync(string key);

    Task<Game?> GetByIdWithDetailsAsync(Guid id);

    Task UpdateAsync(Game game);

    Task<int> GetTotalGamesCountAsync();

    Task<bool> PublisherExistsAsync(Guid publisherId);

    Task<bool> GenresExistAsync(IEnumerable<Guid> genreIds);

    Task<bool> PlatformsExistAsync(IEnumerable<Guid> platformIds);

    Task<bool> HasGamesForPublisherAsync(Guid id);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
