using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class GamesControllerTests
{
    private readonly Mock<IGameEngine> _mockGameEngine = new();
    private readonly Mock<IGameReadService> _mockGameReadService = new();

    [Fact]
    public async Task GetPaginationOptions_ReturnsOk()
    {
        _mockGameEngine
            .Setup(e => e.GetPaginationOptionsAsync())
            .ReturnsAsync(["10", "20", "50", "100", "all"]);

        var result = await CreateController().GetPaginationOptionsAsync();

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsAssignableFrom<IEnumerable<string>>(ok.Value);
        Assert.Equal(5, value.Count());
    }

    [Fact]
    public async Task GetSortingOptions_ReturnsOk()
    {
        _mockGameEngine
            .Setup(e => e.GetSortingOptionsAsync())
            .ReturnsAsync(["MostPopular", "MostCommented", "PriceAsc"]);

        var result = await CreateController().GetSortingOptionsAsync();

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsAssignableFrom<IEnumerable<string>>(ok.Value);
        Assert.Equal(3, value.Count());
    }

    [Fact]
    public async Task GetPublishDateOptions_ReturnsOk()
    {
        _mockGameEngine
            .Setup(e => e.GetPublishDateOptionsAsync())
            .ReturnsAsync(["LastWeek", "LastMonth", "LastYear"]);

        var result = await CreateController().GetPublishDateOptionsAsync();

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsAssignableFrom<IEnumerable<string>>(ok.Value);
        Assert.Equal(3, value.Count());
    }

    [Fact]
    public async Task GetAllGames_ReturnsOkWithPagedGames()
    {
        var response = new PagedGamesResponse
        {
            CurrentPage = 1,
            TotalPages = 1,
            Games =
            [
                new GameListItemResponse
            {
                Id = Guid.NewGuid(),
                Key = "gta-v",
                Name = "GTA V",
                Description = "desc",
                Price = 100,
                UnitInStock = 10,
                Discount = 0,
            },
        ],
        };

        _mockGameReadService
            .Setup(e => e.GetGamesAsync(It.IsAny<GameFilterRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var actionResult = await CreateController().GetAllGamesAsync(new GameFilterRequest());
        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var value = Assert.IsType<PagedGamesResponse>(ok.Value);
        Assert.Single(value.Games);
    }

    [Fact]
    public async Task GetAllGames_NullRequest_UsesDefaultRequest_AndReturnsOk()
    {
        var response = new PagedGamesResponse
        {
            CurrentPage = 1,
            TotalPages = 0,
            Games = [],
        };

        _mockGameReadService
            .Setup(e => e.GetGamesAsync(It.IsAny<GameFilterRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var actionResult = await CreateController().GetAllGamesAsync(null);
        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var value = Assert.IsType<PagedGamesResponse>(ok.Value);
        Assert.Empty(value.Games);

        _mockGameReadService.Verify(
            e => e.GetGamesAsync(It.IsAny<GameFilterRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByKey_GameExists_ReturnsOk()
    {
        var dto = new GameDto
        {
            Id = Guid.NewGuid(),
            Key = "gta-v",
            Name = "GTA V",
            Description = "desc",
            Price = 100,
            UnitInStock = 10,
            Discount = 0,
        };

        _mockGameEngine
            .Setup(e => e.IncrementViewByKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(e => e.GetByKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await CreateController().GetByKeyAsync("gta-v");

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsType<GameDto>(ok.Value);
        Assert.Equal("gta-v", value.Key);
    }

    [Fact]
    public async Task GetByKey_GameNotFound_ReturnsNotFound()
    {
        _mockGameEngine
            .Setup(e => e.IncrementViewByKeyAsync("missing", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(e => e.GetByKeyAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((GameDto?)null);

        var result = await CreateController().GetByKeyAsync("missing");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetByKey_IncrementsViewBeforeReading()
    {
        var dto = new GameDto
        {
            Id = Guid.NewGuid(),
            Key = "gta-v",
            Name = "GTA V",
            Description = "desc",
            Price = 100,
            UnitInStock = 10,
            Discount = 0,
        };

        _mockGameEngine
            .Setup(e => e.IncrementViewByKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(e => e.GetByKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await CreateController().GetByKeyAsync("gta-v");

        Assert.IsType<OkObjectResult>(result);

        _mockGameEngine.Verify(
            e => e.IncrementViewByKeyAsync("gta-v", It.IsAny<CancellationToken>()),
            Times.Once);

        _mockGameReadService.Verify(
            e => e.GetByKeyAsync("gta-v", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetById_GameExists_ReturnsOk()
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
            .Setup(e => e.IncrementViewAsync(id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(e => e.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await CreateController().GetByIdAsync(id);

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsType<GameDto>(ok.Value);
        Assert.Equal(id, value.Id);
    }

    [Fact]
    public async Task GetById_GameNotFound_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        _mockGameEngine
            .Setup(e => e.IncrementViewAsync(id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockGameReadService
            .Setup(e => e.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GameDto?)null);

        var result = await CreateController().GetByIdAsync(id);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetGenresByGameKey_ReturnsOkWithGenres()
    {
        var genres = new List<GenreDto>
        {
            new() { Id = Guid.NewGuid(), Name = "Action" },
            new() { Id = Guid.NewGuid(), Name = "Adventure" },
        };

        _mockGameReadService
            .Setup(e => e.GetGenresByGameKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .ReturnsAsync(genres);

        var result = await CreateController().GetGenresByGameKeyAsync("gta-v");

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsAssignableFrom<List<GenreDto>>(ok.Value);
        Assert.Equal(2, value.Count);
    }

    [Fact]
    public async Task GetPlatformsByGameKey_ReturnsOkWithPlatforms()
    {
        var platforms = new List<PlatformDto>
        {
            new() { Id = Guid.NewGuid(), Type = "Desktop" },
            new() { Id = Guid.NewGuid(), Type = "Mobile" },
        };

        _mockGameReadService
            .Setup(e => e.GetPlatformsByGameKeyAsync("gta-v", It.IsAny<CancellationToken>()))
            .ReturnsAsync(platforms);

        var result = await CreateController().GetPlatformsByGameKeyAsync("gta-v");

        var ok = Assert.IsType<OkObjectResult>(result);
        var value = Assert.IsAssignableFrom<List<PlatformDto>>(ok.Value);
        Assert.Equal(2, value.Count);
    }

    private GamesController CreateController() =>
        new(_mockGameEngine.Object, _mockGameReadService.Object);
}