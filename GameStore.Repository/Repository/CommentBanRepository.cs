using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class CommentBanRepository(GameStoreDbContext context) : ICommentBanRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task AddAsync(CommentBan ban)
    {
        _context.CommentBans.Add(ban);
        await _context.SaveChangesAsync();
    }

    public async Task<CommentBan?> GetActiveBanByUserNameAsync(string userName)
    {
        var normalized = userName.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        return await _context.CommentBans
            .FirstOrDefaultAsync(c =>
                c.UserName != null &&
                c.UserName.ToLower() == normalized &&
                (c.ExpiresAtUtc == null || c.ExpiresAtUtc > now));
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }
}