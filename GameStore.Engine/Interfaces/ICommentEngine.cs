using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface ICommentEngine
{
    Task AddCommentAsync(string gameKey, AddCommentDto dto, CancellationToken cancellationToken);

    Task<List<CommentDto>> GetCommentsByGameKeyAsync(string gameKey);

    Task DeleteCommentAsync(string gameKey, Guid commentId);

    Task UpdateCommentAsync(string gameKey, Guid commentId, string body);

    Task<List<string>> GetBanDurationsAsync(CancellationToken cancellationToken);

    Task BanUserAsync(BanUserDto dto, CancellationToken cancellationToken);
}