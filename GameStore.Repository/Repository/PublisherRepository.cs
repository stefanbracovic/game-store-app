using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class PublisherRepository(GameStoreDbContext context) : IPublisherRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task<Publisher?> GetByIdAsync(Guid id) =>
        await _context.Publisher.FindAsync(id);

    public async Task<Publisher?> GetByCompanyNameAsync(string companyName) =>
        await _context.Publisher.FirstOrDefaultAsync(p => p.CompanyName == companyName);

    public async Task<IEnumerable<Publisher>> GetAllAsync() =>
        await _context.Publisher.ToListAsync();

    public async Task AddAsync(Publisher publisher)
    {
        await _context.Publisher.AddAsync(publisher);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Publisher publisher)
    {
        try
        {
            _context.Publisher.Update(publisher);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("FOREIGN KEY") == true)
        {
            throw new ArgumentException("Cannot update publisher because it is referenced by existing games.");
        }
    }

    public async Task DeleteAsync(Guid id)
    {
        var publisher = await _context.Publisher.FindAsync(id);
        if (publisher != null)
        {
            try
            {
                _context.Publisher.Remove(publisher);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("FOREIGN KEY") == true)
            {
                throw new ArgumentException("Cannot delete publisher because it is referenced by existing games.");
            }
        }
    }

    public async Task<Publisher?> GetPublisherByGameKeyAsync(string key)
    {
        return await _context.Game
            .Where(g => g.Key == key)
            .Select(g => g.Publisher)
            .FirstOrDefaultAsync();
    }

    public async Task<List<Game>> GetGamesByPublisherNameAsync(string companyName)
    {
        return await _context.Game
            .Where(g => g.Publisher.CompanyName == companyName)
            .ToListAsync();
    }

    public async Task<bool> PublisherExistsAsync(Guid publisherId)
    {
        var exists = await _context.Publisher.AnyAsync(p => p.Id == publisherId);
        Console.WriteLine($"Checking publisher {publisherId}, exists = {exists}");
        return exists;
    }
}
