using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface ICommentBanRepository
{
    Task AddAsync(CommentBan ban);

    Task<CommentBan?> GetActiveBanByUserNameAsync(string userName);

    Task SaveChangesAsync();
}