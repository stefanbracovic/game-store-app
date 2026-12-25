using GameStore.Engine.DTO;
using GameStore.Engine.Engine.QueryPipeline;
using GameStore.Repository.Entities;
using Xunit;

namespace GameStore.Test;

public class GameFilteringStepTests
{
    private static readonly Guid GenreAction = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid GenreRpg = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid PlatformPc = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid PlatformXbox = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid PublisherA = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid PublisherB = Guid.Parse("66666666-6666-6666-6666-666666666666");

    [Fact]
    public void Apply_WhenNoFiltersSpecified_ShouldReturnAllGames()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(games, new GameFilterRequest()).ToList();

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void Apply_WhenGenresProvided_ShouldReturnMatchingGames()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(
            games,
            new GameFilterRequest
            {
                Genres = [GenreAction],
            }).ToList();

        Assert.Equal(2, result.Count);
        Assert.All(result, g => Assert.Contains(g.GameGenres, gg => gg.GenreId == GenreAction));
    }

    [Fact]
    public void Apply_WhenPlatformsProvided_ShouldReturnMatchingGames()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(
            games,
            new GameFilterRequest
            {
                Platforms = new List<Guid> { PlatformXbox },
            }).ToList();

        Assert.Single(result);
        Assert.Equal("Forza Horizon", result[0].Name);
    }

    [Fact]
    public void Apply_WhenPublishersProvided_ShouldReturnMatchingGames()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(
            games,
            new GameFilterRequest
            {
                Publishers = [PublisherA],
            }).ToList();

        Assert.Equal(2, result.Count);
        Assert.All(result, g => Assert.Equal(PublisherA, g.PublisherId));
    }

    [Fact]
    public void Apply_WhenPriceRangeProvided_ShouldReturnGamesWithinRange()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(
            games,
            new GameFilterRequest
            {
                MinPrice = 20m,
                MaxPrice = 40m,
            }).ToList();

        Assert.Single(result);
        Assert.Equal("Portal 2", result[0].Name);
    }

    [Fact]
    public void Apply_WhenNameIsTooShort_ShouldIgnoreNameFilter()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(
            games,
            new GameFilterRequest
            {
                Name = "ab",
            }).ToList();

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void Apply_WhenDatePublishingIsLastWeek_ShouldReturnOnlyRecentGames()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(
            games,
            new GameFilterRequest
            {
                DatePublishing = "last week",
            }).ToList();

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, g => g.Name == "Forza Horizon");
    }

    [Fact]
    public void Apply_WhenDatePublishingIsUnknown_ShouldIgnoreDateFilter()
    {
        var now = DateTime.UtcNow;
        var games = BuildGames(now).AsQueryable();
        var sut = new GameFilteringStep();

        var result = sut.Apply(
            games,
            new GameFilterRequest
            {
                DatePublishing = "someday",
            }).ToList();

        Assert.Equal(3, result.Count);
    }

    private static List<Game> BuildGames(DateTime now)
    {
        return
        [
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Halo Infinite",
                Key = "halo-infinite",
                Description = "Shooter",
                Price = 60m,
                UnitInStock = 5,
                Discount = 0,
                PublisherId = PublisherA,
                CreatedAt = now.AddDays(-2),
                GameGenres =
                [
                    new() { GenreId = GenreAction },
                ],
                GamePlatforms =
                [
                    new() { PlatformId = PlatformPc }
                ],
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Portal 2",
                Key = "portal-2",
                Description = "Puzzle",
                Price = 30m,
                UnitInStock = 7,
                Discount = 0,
                PublisherId = PublisherA,
                CreatedAt = now.AddDays(-5),
                GameGenres =
                [
                    new() { GenreId = GenreAction },
                    new() { GenreId = GenreRpg },
                ],
                GamePlatforms =
                [
                    new() { PlatformId = PlatformPc },
                ],
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Forza Horizon",
                Key = "forza-horizon",
                Description = "Racing",
                Price = 50m,
                UnitInStock = 3,
                Discount = 0,
                PublisherId = PublisherB,
                CreatedAt = now.AddDays(-20),
                GameGenres =
                [
                    new() { GenreId = GenreRpg },
                ],
                GamePlatforms =
                [
                    new() { PlatformId = PlatformXbox },
                ],
            },
        ];
    }
}