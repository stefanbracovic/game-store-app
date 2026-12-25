using GameStore.Engine.DTO;
using GameStore.Repository.Entities;

namespace GameStore.Engine.Engine.QueryPipeline;

public interface IGameQueryStep
{
    IQueryable<Game> Apply(IQueryable<Game> query, GameFilterRequest request);
}