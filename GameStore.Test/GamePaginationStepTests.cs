using GameStore.Engine.DTO;
using GameStore.Engine.Engine.QueryPipeline;
using GameStore.Repository;
using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GameStore.Test;

public class GamePaginationStepTests
{
    [Fact]
    public async Task ApplyAsync_WhenNoGamesExist_ShouldReturnEmptyResponse()
    {
        await using var dbContext = CreateDbContext();
        var sut = new GamePaginationStep();

        var result = await sut.ApplyAsync(
            dbContext.Game.OrderBy(x => x.Name),
            new GameFilterRequest());

        Assert.Empty(result.Games);
        Assert.Equal(0, result.TotalPages);
        Assert.Equal(1, result.CurrentPage);
    }

    [Fact]
    public async Task ApplyAsync_WhenPageCountIsAll_ShouldReturnAllGamesOnSinglePage()
    {
        await using var dbContext = CreateDbContext();
        SeedGames(dbContext, 15);

        var sut = new GamePaginationStep();

        var result = await sut.ApplyAsync(
            dbContext.Game.OrderBy(x => x.Name).ThenBy(x => x.Id),
            new GameFilterRequest
            {
                Page = 3,
                PageCount = "all",
            });

        Assert.Equal(15, result.Games.Count);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(1, result.CurrentPage);
        Assert.Equal(string.Empty, result.Games.First().Description);
    }

    [Fact]
    public async Task ApplyAsync_WhenPageCountIsInvalidAndPageIsLessThanOne_ShouldUseDefaults()
    {
        await using var dbContext = CreateDbContext();
        SeedGames(dbContext, 15);

        var sut = new GamePaginationStep();

        var result = await sut.ApplyAsync(
            dbContext.Game.OrderBy(x => x.Name).ThenBy(x => x.Id),
            new GameFilterRequest
            {
                Page = 0,
                PageCount = "banana",
            });

        Assert.Equal(10, result.Games.Count);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(1, result.CurrentPage);
    }

    [Fact]
    public async Task ApplyAsync_WhenRequestedPageExceedsTotalPages_ShouldClampToLastPage()
    {
        await using var dbContext = CreateDbContext();
        SeedGames(dbContext, 15);

        var sut = new GamePaginationStep();

        var result = await sut.ApplyAsync(
            dbContext.Game.OrderBy(x => x.Name).ThenBy(x => x.Id),
            new GameFilterRequest
            {
                Page = 999,
                PageCount = "10",
            });

        Assert.Equal(5, result.Games.Count);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(2, result.CurrentPage);
    }

    private static GameStoreDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new GameStoreDbContext(options);
    }

    private static void SeedGames(GameStoreDbContext dbContext, int count)
    {
#pragma warning disable S6562
        var games = Enumerable.Range(1, count)
            .Select(i => new Game
            {
                Id = Guid.NewGuid(),
                Name = $"Game {i:00}",
                Key = $"game-{i:00}",
                Description = i == 1 ? null : $"Description {i:00}",
                Price = i,
                Discount = i % 3,
                UnitInStock = i * 2,
                PublisherId = Guid.NewGuid(),
                CreatedAt = new DateTime(2024, 1, 1).AddDays(i),
            });
#pragma warning restore S6562

        dbContext.Game.AddRange(games);
        dbContext.SaveChanges();
    }
}