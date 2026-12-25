using GameStore.Engine.DTO;
using GameStore.Engine.Engine.QueryPipeline;
using GameStore.Repository.Entities;
using Xunit;

namespace GameStore.Test;

public class GameSortingStepTests
{
    [Fact]
    public void Apply_WhenSortIsMostPopular_ShouldOrderByViewsThenNameThenId()
    {
        var sut = new GameSortingStep();
        var games = BuildGames().AsQueryable();

        var result = sut.Apply(games, new GameFilterRequest { Sort = "Most popular" }).ToList();

        Assert.Equal(["Alpha", "Zoo", "Middle"], result.Select(x => x.Name));
    }

    [Fact]
    public void Apply_WhenSortIsMostCommented_ShouldOrderByCommentCountThenNameThenId()
    {
        var sut = new GameSortingStep();
        var games = BuildGames().AsQueryable();

        var result = sut.Apply(games, new GameFilterRequest { Sort = "Most commented" }).ToList();

        Assert.Equal(["Zoo", "Middle", "Alpha"], result.Select(x => x.Name));
    }

    [Fact]
    public void Apply_WhenSortIsPriceAsc_ShouldOrderByPriceAscending()
    {
        var sut = new GameSortingStep();
        var games = BuildGames().AsQueryable();

        var result = sut.Apply(games, new GameFilterRequest { Sort = "Price ASC" }).ToList();

        Assert.Equal(["Alpha", "Middle", "Zoo"], result.Select(x => x.Name));
    }

    [Fact]
    public void Apply_WhenSortIsPriceDesc_ShouldOrderByPriceDescending()
    {
        var sut = new GameSortingStep();
        var games = BuildGames().AsQueryable();

        var result = sut.Apply(games, new GameFilterRequest { Sort = "Price DESC" }).ToList();

        Assert.Equal(["Zoo", "Middle", "Alpha"], result.Select(x => x.Name));
    }

    [Fact]
    public void Apply_WhenSortIsNew_ShouldOrderByCreatedAtDescending()
    {
        var sut = new GameSortingStep();
        var games = BuildGames().AsQueryable();

        var result = sut.Apply(games, new GameFilterRequest { Sort = "New" }).ToList();

        Assert.Equal(["Middle", "Alpha", "Zoo"], result.Select(x => x.Name));
    }

    [Fact]
    public void Apply_WhenSortIsUnknown_ShouldOrderByNameThenId()
    {
        var sut = new GameSortingStep();
#pragma warning disable S6562
        var games = new List<Game>
        {
            new()
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                Name = "Same",
                Key = "same-2",
                Price = 20,
                CreatedAt = new DateTime(2024, 1, 1),
            },
            new()
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                Name = "Same",
                Key = "same-1",
                Price = 10,
                CreatedAt = new DateTime(2024, 1, 2),
            },
            new()
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000003"),
                Name = "Zoo",
                Key = "zoo",
                Price = 30,
                CreatedAt = new DateTime(2024, 1, 3),
            },
        }.AsQueryable();
#pragma warning restore S6562

        var result = sut.Apply(games, new GameFilterRequest { Sort = "something else" }).ToList();

        Assert.Equal(
            [
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                Guid.Parse("00000000-0000-0000-0000-000000000002"),
                Guid.Parse("00000000-0000-0000-0000-000000000003"),
            ],
            result.Select(x => x.Id));
    }

    private static List<Game> BuildGames()
    {
#pragma warning disable S6562
        return
        [
            new()
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000003"),
                Name = "Zoo",
                Key = "zoo",
                Price = 30m,
                ViewsCount = 10,
                CreatedAt = new DateTime(2024, 1, 1),
                Comments = [new(), new(), new()],
            },
            new()
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                Name = "Alpha",
                Key = "alpha",
                Price = 10m,
                ViewsCount = 10,
                CreatedAt = new DateTime(2024, 1, 2),
                Comments = [],
            },
            new()
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                Name = "Middle",
                Key = "middle",
                Price = 20m,
                ViewsCount = 5,
                CreatedAt = new DateTime(2024, 1, 3),
                Comments = [new(), new()],
            },
        ];
#pragma warning restore S6562
    }
}