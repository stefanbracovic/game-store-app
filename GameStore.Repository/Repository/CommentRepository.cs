using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class CommentRepository(GameStoreDbContext context) : ICommentRepository
{
    private readonly GameStoreDbContext _context = context;

    public Task<Game?> GetGameByKeyAsync(string key)
    {
        return _context.Game.FirstOrDefaultAsync(g => g.Key == key);
    }

    public Task<Comment?> GetByIdAsync(Guid id)
    {
        return _context.Comments.FirstOrDefaultAsync(c => c.Id == id);
    }

    public Task<Comment?> GetByIdWithGameAsync(Guid id)
    {
        return _context.Comments
            .Include(c => c.Game)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public Task<List<Comment>> GetByGameIdAsync(Guid gameId)
    {
        return _context.Comments
            .Where(c => c.GameId == gameId)
            .OrderBy(c => c.CreatedAtUtc)
            .ToListAsync();
    }

    public Task<List<Comment>> GetQuotesByQuotedCommentIdAsync(Guid quotedCommentId)
    {
        return _context.Comments
            .Where(c => c.QuotedCommentId == quotedCommentId)
            .ToListAsync();
    }

    public async Task AddAsync(Comment comment)
    {
        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Comment comment)
    {
        _context.Comments.Update(comment);
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }
}