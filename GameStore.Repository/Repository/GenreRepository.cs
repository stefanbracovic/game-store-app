using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class GenreRepository(GameStoreDbContext context) : IGenreRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task<Genre?> GetByIdAsync(Guid id)
    {
        return await _context.Genre.FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task<IEnumerable<Genre>> GetAllGenresAsync()
    {
        return await _context.Genre.ToListAsync();
    }

    public async Task AddAsync(Genre genre)
    {
        _context.Genre.Add(genre);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var genre = await _context.Genre.FindAsync(id);
        if (genre == null)
        {
            return false;
        }

        try
        {
            _context.Genre.Remove(genre);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("FOREIGN KEY") == true)
        {
            throw new ArgumentException("Cannot delete genre because it is referenced by existing games.");
        }
    }

    public async Task UpdateAsync(Genre genre)
    {
        try
        {
            _context.Genre.Update(genre);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("FOREIGN KEY") == true)
        {
            throw new ArgumentException("Cannot update genre because it is referenced by existing games.");
        }
    }

    public async Task<IEnumerable<Genre>> GetByParentIdAsync(Guid parentId)
    {
        return await _context.Genre
            .Where(g => g.ParentGenreId == parentId)
            .ToListAsync();
    }
}
