using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class PlatformRepository(GameStoreDbContext context) : IPlatformRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task<Platform?> GetByIdAsync(Guid id)
    {
        return await _context.Platform.FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IEnumerable<Platform>> GetAllPlatformsAsync()
    {
        return await _context.Platform.ToListAsync();
    }

    public async Task<bool> ExistsByTypeAsync(string type)
    {
        return await _context.Platform.AnyAsync(p => p.Type == type);
    }

    public async Task AddAsync(Platform platform)
    {
        _context.Platform.Add(platform);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteByIdAsync(Guid id)
    {
        var platform = await _context.Platform.FirstOrDefaultAsync(p => p.Id == id);

        if (platform is null)
        {
            return false;
        }

        try
        {
            _context.Platform.Remove(platform);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("FOREIGN KEY") == true)
        {
            throw new ArgumentException("Cannot delete platform because it is referenced by existing games.");
        }
    }

    public async Task UpdateAsync(Platform platform)
    {
        try
        {
            _context.Platform.Update(platform);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("FOREIGN KEY") == true)
        {
            throw new ArgumentException("Cannot update platform because it is referenced by existing games.");
        }
    }

    public async Task<bool> PlatformExistsAsync(Guid id)
    {
        return await _context.Platform.AnyAsync(p => p.Id == id);
    }
}
