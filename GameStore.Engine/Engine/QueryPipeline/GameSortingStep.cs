using GameStore.Engine.DTO;
using GameStore.Repository.Entities;

namespace GameStore.Engine.Engine.QueryPipeline;

public sealed class GameSortingStep : IGameQueryStep
{
    public IQueryable<Game> Apply(IQueryable<Game> query, GameFilterRequest request)
    {
        return request.Sort switch
        {
            "Most popular" => query.OrderByDescending(g => g.ViewsCount).ThenBy(g => g.Name).ThenBy(g => g.Id),
            "Most commented" => query.OrderByDescending(g => g.Comments.Count).ThenBy(g => g.Name).ThenBy(g => g.Id),
            "Price ASC" => query.OrderBy(g => g.Price).ThenBy(g => g.Name).ThenBy(g => g.Id),
            "Price DESC" => query.OrderByDescending(g => g.Price).ThenBy(g => g.Name).ThenBy(g => g.Id),
            "New" => query.OrderByDescending(g => g.CreatedAt).ThenBy(g => g.Name).ThenBy(g => g.Id),
            _ => query.OrderBy(g => g.Name).ThenBy(g => g.Id),
        };
    }
}