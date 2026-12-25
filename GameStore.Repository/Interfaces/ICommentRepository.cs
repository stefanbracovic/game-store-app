using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface ICommentRepository
{
    Task<Game?> GetGameByKeyAsync(string key);

    Task<Comment?> GetByIdAsync(Guid id);

    Task<Comment?> GetByIdWithGameAsync(Guid id);

    Task<List<Comment>> GetByGameIdAsync(Guid gameId);

    Task<List<Comment>> GetQuotesByQuotedCommentIdAsync(Guid quotedCommentId);

    Task AddAsync(Comment comment);

    Task UpdateAsync(Comment comment);

    Task SaveChangesAsync();
}