using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class GamesControllerMongoReadTests
{
    private readonly Mock<IGameEngine> _mockGameEngine = new();
    private readonly Mock<IGameReadService> _mockGameReadService = new();

    [Fact]
    public async Task GetAllGames_ReturnsOkWithPagedGamesFromMongo()
    {
        var response = new PagedGamesResponse
        {
            Games =
            [
                new GameListItemResponse
                {
                    Id = Guid.NewGuid(),
                    Key = "gta-v",
                    Name = "GTA V",
                    Description = "desc",
                    Price = 100,
                    Discount = 0,
                    UnitInStock = 3,
                },
            ],
            CurrentPage = 1,
            TotalPages = 1,
        };

        _mockGameReadService
            .Setup(x => x.GetGamesAsync(It.IsAny<GameFilterRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var result = await CreateController().GetAllGamesAsync(new GameFilterRequest());

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsType<PagedGamesResponse>(ok.Value);
        Assert.Single(value.Games);

        _mockGameReadService.Verify(
            x => x.GetGamesAsync(It.IsAny<GameFilterRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByKey_GameExists_ReturnsOkFromMongo()
    {
        var dto = new GameDto
        {
            Id = Guid.NewGuid(),
            Key = "gta-v",
            Name = "GTA V",
            Description = "desc",
            Price = 50,
            UnitInStock = 5,
            Discount = 0,
        };

        _mockGameEngine
            .Setup(x => x.IncrementViewByKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(x => x.GetByKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await CreateController().GetByKeyAsync("gta-v");

        var ok = Assert.IsType<OkObjectResult>(result);
        var game = Assert.IsType<GameDto>(ok.Value);
        Assert.Equal("gta-v", game.Key);
    }

    [Fact]
    public async Task GetByKey_GameMissing_ReturnsNotFound()
    {
        _mockGameEngine
            .Setup(x => x.IncrementViewByKeyAsync("missing", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(x => x.GetByKeyAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((GameDto?)null);

        var result = await CreateController().GetByKeyAsync("missing");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetById_GameExists_ReturnsOkFromMongo()
    {
        var id = Guid.NewGuid();

        var dto = new GameDto
        {
            Id = id,
            Key = "witcher-3",
            Name = "Witcher 3",
            Description = "desc",
            Price = 80,
            UnitInStock = 7,
            Discount = 5,
        };

        _mockGameEngine
            .Setup(x => x.IncrementViewAsync(id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await CreateController().GetByIdAsync(id);

        var ok = Assert.IsType<OkObjectResult>(result);
        var game = Assert.IsType<GameDto>(ok.Value);
        Assert.Equal(id, game.Id);
    }

    [Fact]
    public async Task GetGenresByGameKey_ReturnsOkWithGenresFromMongo()
    {
        var genres = new List<GenreDto>
        {
            new() { Id = Guid.NewGuid(), Name = "Action" },
        };

        _mockGameReadService
            .Setup(x => x.GetGenresByGameKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .ReturnsAsync(genres);

        var result = await CreateController().GetGenresByGameKeyAsync("gta-v");

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsAssignableFrom<List<GenreDto>>(ok.Value);
        Assert.Single(value);
    }

    [Fact]
    public async Task GetPlatformsByGameKey_ReturnsOkWithPlatformsFromMongo()
    {
        var platforms = new List<PlatformDto>
        {
            new() { Id = Guid.NewGuid(), Type = "Desktop" },
        };

        _mockGameReadService
            .Setup(x => x.GetPlatformsByGameKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .ReturnsAsync(platforms);

        var result = await CreateController().GetPlatformsByGameKeyAsync("gta-v");

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsAssignableFrom<List<PlatformDto>>(ok.Value);
        Assert.Single(value);
    }

    private GamesController CreateController() =>
        new(_mockGameEngine.Object, _mockGameReadService.Object);
}