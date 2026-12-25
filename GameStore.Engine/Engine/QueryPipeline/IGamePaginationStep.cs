using GameStore.Engine.DTO;
using GameStore.Repository.Entities;

namespace GameStore.Engine.Engine.QueryPipeline;

public interface IGamePaginationStep
{
    Task<PagedGamesResponse> ApplyAsync(
        IQueryable<Game> query,
        GameFilterRequest request,
        CancellationToken cancellationToken = default);
}