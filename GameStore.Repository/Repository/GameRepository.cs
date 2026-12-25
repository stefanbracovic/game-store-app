using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class GameRepository(GameStoreDbContext context) : IGameRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task<Game?> GetByIdAsync(Guid id)
    {
        return await _context.Game.FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task<Game?> GetByKeyAsync(string key)
    {
        return await _context.Game.FirstOrDefaultAsync(g => g.Key == key);
    }

    public async Task<IEnumerable<Game>> GetAllGamesAsync()
    {
        return await _context.Game.ToListAsync();
    }

    public async Task<Game?> GetByIdWithRelationsAsync(Guid id)
    {
        return await _context.Game
            .Include(g => g.GamePlatforms)
                .ThenInclude(gp => gp.Platform)
            .Include(g => g.GameGenres)
                .ThenInclude(gg => gg.Genre)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task<IEnumerable<Platform>> GetPlatformsByGameKeyAsync(string key)
    {
        return await _context.Game
            .Where(g => g.Key == key)
            .SelectMany(g => g.GamePlatforms.Select(gp => gp.Platform))
            .Distinct()
            .ToListAsync();
    }

    public async Task<IEnumerable<Genre>> GetGenresByGameKeyAsync(string key)
    {
        return await _context.Game
            .Where(g => g.Key == key)
            .SelectMany(g => g.GameGenres.Select(gg => gg.Genre))
            .Distinct()
            .ToListAsync();
    }

    public async Task<IEnumerable<Game>> GetGamesByGenreIdAsync(Guid genreId)
    {
        return await _context.Game
            .Where(g => g.GameGenres.Any(gg => gg.GenreId == genreId))
            .ToListAsync();
    }

    public async Task<IEnumerable<Game>> GetGamesByPlatformIdAsync(Guid platformId)
    {
        return await _context.Game
            .Where(g => g.GamePlatforms.Any(gp => gp.PlatformId == platformId))
            .ToListAsync();
    }

    public async Task<IEnumerable<Game>> GetGamesByPublisherNameAsync(string publisherName)
    {
        return await _context.Game
            .Include(g => g.Publisher)
            .Where(g => g.Publisher.CompanyName == publisherName)
            .ToListAsync();
    }

    public Task AddAsync(Game game)
    {
        _context.Game.Add(game);
        return Task.CompletedTask;
    }

    public async Task<bool> DeleteByKeyAsync(string key)
    {
        var game = await _context.Game.FirstOrDefaultAsync(g => g.Key == key);

        if (game is null)
        {
            return false;
        }

        _context.Game.Remove(game);
        return true;
    }

    public async Task<Game?> GetByIdWithDetailsAsync(Guid id)
    {
        return await _context.Game
            .Include(g => g.Publisher)
            .Include(g => g.GameGenres)
                .ThenInclude(gg => gg.Genre)
            .Include(g => g.GamePlatforms)
                .ThenInclude(gp => gp.Platform)
            .Include(g => g.Comments)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    public Task UpdateAsync(Game game)
    {
        _context.Game.Update(game);
        return Task.CompletedTask;
    }

    public Task<int> GetTotalGamesCountAsync()
    {
        return _context.Game.CountAsync();
    }

    public async Task<bool> PublisherExistsAsync(Guid publisherId)
    {
        return await _context.Publisher.AnyAsync(p => p.Id == publisherId);
    }

    public async Task<bool> GenresExistAsync(IEnumerable<Guid> genreIds)
    {
        var genreIdList = genreIds.Distinct().ToList();
        var count = await _context.Genre.CountAsync(g => genreIdList.Contains(g.Id));
        return count == genreIdList.Count;
    }

    public async Task<bool> PlatformsExistAsync(IEnumerable<Guid> platformIds)
    {
        var platformIdList = platformIds.Distinct().ToList();
        var count = await _context.Platform.CountAsync(p => platformIdList.Contains(p.Id));
        return count == platformIdList.Count;
    }

    public Task<bool> HasGamesForPublisherAsync(Guid id)
    {
        return _context.Game.AnyAsync(g => g.PublisherId == id);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}