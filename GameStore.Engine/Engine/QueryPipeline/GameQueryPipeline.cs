using GameStore.Engine.DTO;
using GameStore.Repository.Entities;

namespace GameStore.Engine.Engine.QueryPipeline;

public sealed class GameQueryPipeline(IEnumerable<IGameQueryStep> steps)
{
    private readonly IEnumerable<IGameQueryStep> _steps = steps;

    public IQueryable<Game> Apply(IQueryable<Game> query, GameFilterRequest request)
    {
        foreach (var step in _steps)
        {
            query = step.Apply(query, request);
        }

        return query;
    }
}