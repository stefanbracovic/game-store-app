using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface ICommentReadService
{
    Task<List<CommentDto>> GetCommentsByGameKeyAsync(string gameKey, CancellationToken cancellationToken = default);
}