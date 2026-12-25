using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Engine.Engine.Outbox;
using GameStore.Engine.Engine.QueryPipeline;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Xunit;

namespace GameStore.Test;

public class GameEngineBranchTests
{
    [Fact]
    public async Task GetByIdAsyncWhenRepositoryReturnsNullShouldReturnNull()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var id = Guid.NewGuid();

        gameRepository
            .Setup(x => x.GetByIdAsync(id))
            .ReturnsAsync((Game?)null);

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetByIdAsync(id);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsyncWhenNullableFieldsAreNullShouldMapEmptyStrings()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var id = Guid.NewGuid();

        gameRepository
            .Setup(x => x.GetByIdAsync(id))
            .ReturnsAsync(new Game
            {
                Id = id,
                Name = null,
                Key = null,
                Description = null,
                Price = 10,
                UnitInStock = 2,
                Discount = 0,
                PublisherId = Guid.NewGuid(),
            });

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetByIdAsync(id);

        Assert.NotNull(result);
        Assert.Equal(string.Empty, result!.Name);
        Assert.Equal(string.Empty, result.Key);
        Assert.Equal(string.Empty, result.Description);
    }

    [Fact]
    public async Task GetByKeyAsyncWhenRepositoryReturnsNullShouldReturnNull()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();

        gameRepository
            .Setup(x => x.GetByKeyAsync("missing"))
            .ReturnsAsync((Game?)null);

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetByKeyAsync("missing");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByKeyAsyncWhenGameExistsShouldMapDto()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.GetByKeyAsync("halo"))
            .ReturnsAsync(new Game
            {
                Id = Guid.NewGuid(),
                Name = "Halo",
                Key = "halo",
                Description = "Sci-fi shooter",
                Price = 59.99m,
                UnitInStock = 7,
                Discount = 4,
                PublisherId = publisherId,
            });

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetByKeyAsync("halo");

        Assert.NotNull(result);
        Assert.Equal("Halo", result!.Name);
        Assert.Equal("halo", result.Key);
        Assert.Equal("Sci-fi shooter", result.Description);
        Assert.Equal(59.99m, result.Price);
        Assert.Equal(7, result.UnitInStock);
        Assert.Equal(4, result.Discount);
        Assert.Equal(publisherId, result.PublisherId);
    }

    [Fact]
    public async Task GetPlatformsByGameKeyAsyncShouldMapPlatforms()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var platformId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.GetPlatformsByGameKeyAsync("halo"))
            .ReturnsAsync(
            [
                new()
                {
                    Id = platformId,
                    Type = "PC",
                },
            ]);

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetPlatformsByGameKeyAsync("halo");

        Assert.Single(result);
        Assert.Equal(platformId, result[0].Id);
        Assert.Equal("PC", result[0].Type);
    }

    [Fact]
    public async Task GetGenresByGameKeyAsyncShouldMapGenres()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var genreId = Guid.NewGuid();
        var parentGenreId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.GetGenresByGameKeyAsync("halo"))
            .ReturnsAsync(
            [
                new()
                {
                    Id = genreId,
                    Name = "Action",
                    ParentGenreId = parentGenreId,
                },
            ]);

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetGenresByGameKeyAsync("halo");

        Assert.Single(result);
        Assert.Equal(genreId, result[0].Id);
        Assert.Equal("Action", result[0].Name);
        Assert.Equal(parentGenreId, result[0].ParentGenreId);
    }

    [Fact]
    public async Task GetGamesByGenreIdAsyncShouldMapGames()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var genreId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.GetGamesByGenreIdAsync(genreId))
            .ReturnsAsync(
            [
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Halo",
                    Key = "halo",
                    Description = "Sci-fi shooter",
                    Price = 50,
                    UnitInStock = 3,
                    Discount = 0,
                    PublisherId = Guid.NewGuid(),
                },
            ]);

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetGamesByGenreIdAsync(genreId);

        Assert.Single(result);
        Assert.Equal("Halo", result[0].Name);
        Assert.Equal("halo", result[0].Key);
    }

    [Fact]
    public async Task GetGamesByPlatformIdAsyncShouldMapGames()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var platformId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.GetGamesByPlatformIdAsync(platformId))
            .ReturnsAsync(
            [
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Halo",
                    Key = "halo",
                    Description = "Sci-fi shooter",
                    Price = 50,
                    UnitInStock = 3,
                    Discount = 0,
                    PublisherId = Guid.NewGuid(),
                },
            ]);

        var sut = CreateSut(gameRepository, dbContext);

        var result = await sut.GetGamesByPlatformIdAsync(platformId);

        Assert.Single(result);
        Assert.Equal("Halo", result[0].Name);
        Assert.Equal("halo", result[0].Key);
    }

    [Fact]
    public async Task CreateAsyncWhenNameIsBlankShouldThrowValidationException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidCreateDto(publisherId, genreId, platformId);
        dto.Name = " ";

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsyncWhenKeyIsBlankShouldThrowValidationException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidCreateDto(publisherId, genreId, platformId);
        dto.Key = " ";

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsyncWhenPriceIsZeroShouldThrowValidationException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidCreateDto(publisherId, genreId, platformId);
        dto.Price = 0;

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsyncWhenUnitInStockIsNegativeShouldThrowValidationException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidCreateDto(publisherId, genreId, platformId);
        dto.UnitInStock = -1;

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsyncWhenPublisherDoesNotExistShouldThrowValidationException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.PublisherExistsAsync(publisherId))
            .ReturnsAsync(false);

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidCreateDto(publisherId, genreId, platformId);

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsyncWhenGenresDoNotExistShouldThrowValidationException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.PublisherExistsAsync(publisherId))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.GenresExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(false);

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidCreateDto(publisherId, genreId, platformId);

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsyncWhenPlatformsDoNotExistShouldThrowValidationException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        gameRepository
            .Setup(x => x.PublisherExistsAsync(publisherId))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.GenresExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.PlatformsExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(false);

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidCreateDto(publisherId, genreId, platformId);

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task UpdateGameAsyncWhenGameDoesNotExistShouldThrowNotFoundException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();

        var gameId = Guid.NewGuid();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        SetupValidReferenceChecks(gameRepository, publisherId);

        gameRepository
            .Setup(x => x.GetByIdWithDetailsAsync(gameId))
            .ReturnsAsync((Game?)null);

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidUpdateDto(gameId, publisherId, genreId, platformId);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.UpdateGameAsync(dto));
    }

    [Fact]
    public async Task UpdateGameAsyncWhenKeyBelongsToAnotherGameShouldThrowConflictException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();

        var gameId = Guid.NewGuid();
        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var existingGame = new Game
        {
            Id = gameId,
            Name = "Old Halo",
            Key = "old-halo",
            Description = "Old",
            Price = 20,
            UnitInStock = 2,
            Discount = 0,
            PublisherId = publisherId,
            Version = 1,
        };

        SetupValidReferenceChecks(gameRepository, publisherId);

        gameRepository
            .Setup(x => x.GetByIdWithDetailsAsync(gameId))
            .ReturnsAsync(existingGame);

        gameRepository
            .Setup(x => x.GetByKeyAsync("halo-updated"))
            .ReturnsAsync(new Game
            {
                Id = Guid.NewGuid(),
                Key = "halo-updated",
                Name = "Someone Else Game",
            });

        var sut = CreateSut(gameRepository, dbContext);

        var dto = CreateValidUpdateDto(gameId, publisherId, genreId, platformId);

        await Assert.ThrowsAsync<ConflictException>(() => sut.UpdateGameAsync(dto));
    }

    [Fact]
    public async Task DeleteByKeyAsyncWhenGameDoesNotExistShouldThrowNotFoundException()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var sut = CreateSut(gameRepository, dbContext);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.DeleteByKeyAsync("missing-key"));
    }

    [Fact]
    public async Task IncrementViewByKeyAsyncWhenGameDoesNotExistShouldNotSaveChanges()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var sut = CreateSut(gameRepository, dbContext);

        await sut.IncrementViewByKeyAsync("missing-key");

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task IncrementViewAsyncWhenGameDoesNotExistShouldNotSaveChanges()
    {
        using var dbContext = CreateDbContext();
        var gameRepository = new Mock<IGameRepository>();
        var sut = CreateSut(gameRepository, dbContext);

        await sut.IncrementViewAsync(Guid.NewGuid());

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static GameStoreDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new GameStoreDbContext(options);
    }

    private static GameEngine CreateSut(
        Mock<IGameRepository> gameRepository,
        GameStoreDbContext dbContext)
    {
        // Provide null for GameQueryPipeline and IImageStorageService, and Mock for IMemoryCache
        return new GameEngine(
            gameRepository.Object,
            null!,
            Mock.Of<IGamePaginationStep>(),
            Mock.Of<IOutboxWriter>(),
            null!, // IImageStorageService
            dbContext,
            Mock.Of<IMemoryCache>());
    }

    private static CreateGameDto CreateValidCreateDto(
        Guid publisherId,
        Guid genreId,
        Guid platformId) => new()
        {
            Name = "Halo",
            Key = "halo",
            Description = "Sci-fi shooter",
            Price = 59.99m,
            UnitInStock = 5,
            Discount = 0,
            PublisherId = publisherId,
            GenreIds = [genreId],
            PlatformIds = [platformId],
        };

    private static UpdateGameDto CreateValidUpdateDto(
        Guid gameId,
        Guid publisherId,
        Guid genreId,
        Guid platformId) => new()
        {
            Id = gameId,
            Name = "Halo Updated",
            Key = "halo-updated",
            Description = "Updated",
            Price = 65,
            UnitInStock = 9,
            Discount = 3,
            PublisherId = publisherId,
            Genres = [genreId],
            Platforms = [platformId],
        };

    private static void SetupValidReferenceChecks(Mock<IGameRepository> gameRepository, Guid publisherId)
    {
        gameRepository
            .Setup(x => x.PublisherExistsAsync(publisherId))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.GenresExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.PlatformsExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }
}