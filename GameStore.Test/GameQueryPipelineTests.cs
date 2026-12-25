using GameStore.Engine.DTO;
using GameStore.Engine.Engine.QueryPipeline;
using GameStore.Repository.Entities;
using Xunit;

namespace GameStore.Test;

public class GameQueryPipelineTests
{
    [Fact]
    public void Apply_WhenNoStepsExist_ShouldReturnOriginalQueryContents()
    {
        var games = new List<Game>
        {
            new() { Id = Guid.NewGuid(), Name = "Alpha", Key = "alpha" },
            new() { Id = Guid.NewGuid(), Name = "Beta", Key = "beta" },
        }.AsQueryable();

        var sut = new GameQueryPipeline([]);

        var result = sut.Apply(games, new GameFilterRequest()).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal(["Alpha", "Beta"], result.Select(x => x.Name));
    }

#pragma warning disable SA1201 // Elements should appear in the correct order
    private static readonly string[] Expected = ["filter-price", "sort-desc", "take-one"];
#pragma warning restore SA1201 // Elements should appear in the correct order

    [Fact]
    public void Apply_ShouldRunStepsInOrder()
    {
        var calls = new List<string>();

        var step1 = new TrackingStep(
            "filter-price",
            calls,
            query => query.Where(x => x.Price >= 20));

        var step2 = new TrackingStep(
            "sort-desc",
            calls,
            query => query.OrderByDescending(x => x.Name));

        var step3 = new TrackingStep(
            "take-one",
            calls,
            query => query.Take(1));

        var sut = new GameQueryPipeline([step1, step2, step3]);

        var games = new List<Game>
        {
            new() { Id = Guid.NewGuid(), Name = "Alpha", Key = "alpha", Price = 10 },
            new() { Id = Guid.NewGuid(), Name = "Beta", Key = "beta", Price = 20 },
            new() { Id = Guid.NewGuid(), Name = "Gamma", Key = "gamma", Price = 30 },
        }.AsQueryable();

        var result = sut.Apply(games, new GameFilterRequest()).ToList();

        Assert.Equal(Expected, calls);
        Assert.Single(result);
        Assert.Equal("Gamma", result[0].Name);
    }

    private sealed class TrackingStep(
        string name,
        List<string> calls,
        Func<IQueryable<Game>, IQueryable<Game>> transform) : IGameQueryStep
    {
        private readonly string _name = name;
        private readonly List<string> _calls = calls;
        private readonly Func<IQueryable<Game>, IQueryable<Game>> _transform = transform;

        public IQueryable<Game> Apply(IQueryable<Game> query, GameFilterRequest request)
        {
            _calls.Add(_name);
            return _transform(query);
        }
    }
}