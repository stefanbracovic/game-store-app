using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

public class GameEngineTests
{
    [Fact]
    public async Task CreateAsyncShouldCreateGameWithVersion1AndWriteThreeOutboxEvents()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var genre1 = Guid.NewGuid();
        var genre2 = Guid.NewGuid();
        var platform1 = Guid.NewGuid();
        var platform2 = Guid.NewGuid();

        SeedLookups(
            dbContext,
            genre1,
            genre2,
            platform1,
            platform2);

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        SetupValidationMocks(
            gameRepository,
            publisherId);

        gameRepository
            .Setup(x => x.GetByKeyAsync("halo"))
            .ReturnsAsync((Game?)null);

        Game? addedGame = null;

        gameRepository
            .Setup(x => x.AddAsync(It.IsAny<Game>()))
            .Callback<Game>(g => addedGame = g)
            .Returns(Task.CompletedTask);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var input = new CreateGameDto
        {
            Name = "Halo",
            Key = "halo",
            Description = "Sci-fi shooter",
            Price = 59.99m,
            UnitInStock = 10,
            Discount = 0,
            PublisherId = publisherId,
            GenreIds = [genre1, genre1, genre2],
            PlatformIds = [platform1, platform1, platform2],
        };

        var result = await sut.CreateAsync(input);

        Assert.NotNull(addedGame);
        Assert.Equal(addedGame!.Id, result.Id);
        Assert.Equal("Halo", addedGame.Name);
        Assert.Equal("halo", addedGame.Key);
        Assert.Equal(1, addedGame.Version);
        Assert.Equal(2, addedGame.GameGenres.Count);
        Assert.Equal(2, addedGame.GamePlatforms.Count);

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GameCreated,
                addedGame.Id,
                "Game",
                1,
                It.Is<GameCreatedEvent>(e =>
                    e.GameId == addedGame.Id &&
                    e.Key == "halo" &&
                    e.Name == "Halo" &&
                    e.Version == 1),
                CancellationToken.None),
            Times.Once);

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GameGenresChanged,
                addedGame.Id,
                "Game",
                1,
                It.Is<GameGenresChangedEvent>(e =>
                    e.GameId == addedGame.Id &&
                    e.Version == 1 &&
                    e.Genres.Count == 2),
                CancellationToken.None),
            Times.Once);

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GamePlatformsChanged,
                addedGame.Id,
                "Game",
                1,
                It.Is<GamePlatformsChangedEvent>(e =>
                    e.GameId == addedGame.Id &&
                    e.Version == 1 &&
                    e.Platforms.Count == 2),
                CancellationToken.None),
            Times.Once);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsyncWhenKeyAlreadyExistsShouldThrowConflictExceptionAndNotWriteOutbox()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        SeedLookups(
            dbContext,
            genreId,
            Guid.NewGuid(),
            platformId,
            Guid.NewGuid());

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        SetupValidationMocks(
            gameRepository,
            publisherId);

        gameRepository
            .Setup(x => x.GetByKeyAsync("halo"))
            .ReturnsAsync(new Game
            {
                Id = Guid.NewGuid(),
                Key = "halo",
                Name = "Existing",
            });

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var input = new CreateGameDto
        {
            Name = "Halo",
            Key = "halo",
            Description = "Sci-fi shooter",
            Price = 59.99m,
            UnitInStock = 10,
            Discount = 0,
            PublisherId = publisherId,
            GenreIds = [genreId],
            PlatformIds = [platformId],
        };

        await Assert.ThrowsAsync<ConflictException>(() => sut.CreateAsync(input));

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        gameRepository.Verify(
            x => x.AddAsync(It.IsAny<Game>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateGameAsyncShouldIncrementVersionReplaceRelationsAndWriteThreeOutboxEvents()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var oldGenre = Guid.NewGuid();
        var newGenre1 = Guid.NewGuid();
        var newGenre2 = Guid.NewGuid();
        var oldPlatform = Guid.NewGuid();
        var newPlatform1 = Guid.NewGuid();
        var newPlatform2 = Guid.NewGuid();

        dbContext.Genre.AddRange(
            new Genre
            {
                Id = oldGenre,
                Name = "Old Genre",
            },
            new Genre
            {
                Id = newGenre1,
                Name = "Action",
            },
            new Genre
            {
                Id = newGenre2,
                Name = "RPG",
            });

        dbContext.Platform.AddRange(
            new Platform
            {
                Id = oldPlatform,
                Type = "Old Platform",
            },
            new Platform
            {
                Id = newPlatform1,
                Type = "PC",
            },
            new Platform
            {
                Id = newPlatform2,
                Type = "Xbox",
            });

        await dbContext.SaveChangesAsync();

        var existingGame = new Game
        {
            Id = Guid.NewGuid(),
            Name = "Old Halo",
            Key = "old-halo",
            Description = "Old",
            Price = 20,
            UnitInStock = 2,
            Discount = 0,
            PublisherId = publisherId,
            Version = 4,
            GameGenres =
            [
                new()
                {
                    GenreId = oldGenre,
                },
            ],
            GamePlatforms =
            [
                new()
                {
                    PlatformId = oldPlatform,
                },
            ],
        };

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        SetupValidationMocks(
            gameRepository,
            publisherId);

        gameRepository
            .Setup(x => x.GetByIdWithDetailsAsync(existingGame.Id))
            .ReturnsAsync(existingGame);

        gameRepository
            .Setup(x => x.GetByKeyAsync("halo-updated"))
            .ReturnsAsync((Game?)null);

        gameRepository
            .Setup(x => x.UpdateAsync(existingGame))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var dto = new UpdateGameDto
        {
            Id = existingGame.Id,
            Name = "Halo Updated",
            Key = "halo-updated",
            Description = "New description",
            Price = 70,
            UnitInStock = 99,
            Discount = 5,
            PublisherId = publisherId,
            Genres = [newGenre1, newGenre1, newGenre2],
            Platforms = [newPlatform1, newPlatform1, newPlatform2],
        };

        var result = await sut.UpdateGameAsync(dto);

        Assert.Equal(existingGame.Id, result.Id);
        Assert.Equal("Halo Updated", existingGame.Name);
        Assert.Equal("halo-updated", existingGame.Key);
        Assert.Equal("New description", existingGame.Description);
        Assert.Equal(70, existingGame.Price);
        Assert.Equal(99, existingGame.UnitInStock);
        Assert.Equal(5, existingGame.Discount);
        Assert.Equal(5, existingGame.Version);

        Assert.Equal(2, existingGame.GameGenres.Count);
        Assert.Contains(existingGame.GameGenres, x => x.GenreId == newGenre1);
        Assert.Contains(existingGame.GameGenres, x => x.GenreId == newGenre2);

        Assert.Equal(2, existingGame.GamePlatforms.Count);
        Assert.Contains(existingGame.GamePlatforms, x => x.PlatformId == newPlatform1);
        Assert.Contains(existingGame.GamePlatforms, x => x.PlatformId == newPlatform2);

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GameUpdated,
                existingGame.Id,
                "Game",
                5,
                It.Is<GameUpdatedEvent>(e =>
                    e.GameId == existingGame.Id &&
                    e.Name == "Halo Updated" &&
                    e.Key == "halo-updated" &&
                    e.Version == 5),
                CancellationToken.None),
            Times.Once);

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GameGenresChanged,
                existingGame.Id,
                "Game",
                5,
                It.Is<GameGenresChangedEvent>(e =>
                    e.GameId == existingGame.Id &&
                    e.Version == 5 &&
                    e.Genres.Count == 2),
                CancellationToken.None),
            Times.Once);

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GamePlatformsChanged,
                existingGame.Id,
                "Game",
                5,
                It.Is<GamePlatformsChangedEvent>(e =>
                    e.GameId == existingGame.Id &&
                    e.Version == 5 &&
                    e.Platforms.Count == 2),
                CancellationToken.None),
            Times.Once);

        gameRepository.Verify(
            x => x.UpdateAsync(existingGame),
            Times.Once);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteByKeyAsyncShouldIncrementVersionWriteDeleteEventSoftDeleteGameAndRemoveImage()
    {
        using var dbContext = CreateDbContext();

        var game = new Game
        {
            Id = Guid.NewGuid(),
            Name = "Halo",
            Key = "halo",
            Price = 50,
            UnitInStock = 4,
            PublisherId = Guid.NewGuid(),
            Version = 2,
            IsDeleted = false,
        };

        dbContext.Game.Add(game);
        await dbContext.SaveChangesAsync();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();
        var imageStorage = new Mock<IImageStorageService>();
        var cache = new MemoryCache(new MemoryCacheOptions());

        cache.Set("game-image:halo", (new byte[] { 1 }, "image/png"));

        gameRepository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        imageStorage
            .Setup(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(gameRepository, outboxWriter, dbContext, imageStorage, cache);

        var deleted = await sut.DeleteByKeyAsync("halo");

        Assert.True(deleted);
        Assert.True(game.IsDeleted);
        Assert.Equal(3, game.Version);
        Assert.Equal(EntityState.Modified, dbContext.Entry(game).State);
        Assert.False(cache.TryGetValue("game-image:halo", out _));

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GameDeleted,
                game.Id,
                "Game",
                3,
                It.Is<GameDeletedEvent>(e =>
                    e.GameId == game.Id &&
                    e.Key == "halo" &&
                    e.Version == 3),
                CancellationToken.None),
            Times.Once);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        imageStorage.Verify(
            x => x.DeleteAsync($"games/{game.Id}", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IncrementViewByKeyAsyncShouldIncrementViewsIncrementVersionAndWriteViewedEvent()
    {
        using var dbContext = CreateDbContext();

        var game = new Game
        {
            Id = Guid.NewGuid(),
            Name = "Halo",
            Key = "halo",
            Price = 50,
            UnitInStock = 4,
            PublisherId = Guid.NewGuid(),
            ViewsCount = 7,
            Version = 11,
        };

        dbContext.Game.Add(game);
        await dbContext.SaveChangesAsync();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        gameRepository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        await sut.IncrementViewByKeyAsync("halo");

        Assert.Equal(8, game.ViewsCount);
        Assert.Equal(12, game.Version);

        outboxWriter.Verify(
            x => x.AddAsync(
                OutboxEventTypes.GameViewed,
                game.Id,
                "Game",
                12,
                It.Is<GameViewedEvent>(e =>
                    e.GameId == game.Id &&
                    e.Key == "halo" &&
                    e.ViewsCount == 8 &&
                    e.Version == 12),
                It.IsAny<CancellationToken>()),
            Times.Once);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IncrementViewByKeyAsyncWhenGameDoesNotExistShouldDoNothing()
    {
        using var dbContext = CreateDbContext();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        await sut.IncrementViewByKeyAsync("missing-key");

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateGameAsyncWhenGameDoesNotExistShouldThrowNotFoundExceptionAndNotWriteOutbox()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        SetupValidationMocks(
            gameRepository,
            publisherId);

        gameRepository
            .Setup(x => x.GetByIdWithDetailsAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Game?)null);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var dto = new UpdateGameDto
        {
            Id = Guid.NewGuid(),
            Name = "Halo",
            Key = "halo",
            Description = "test",
            Price = 10,
            UnitInStock = 1,
            Discount = 0,
            PublisherId = publisherId,
            Genres = [Guid.NewGuid()],
            Platforms = [Guid.NewGuid()],
        };

        await Assert.ThrowsAsync<NotFoundException>(() => sut.UpdateGameAsync(dto));

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateGameAsyncWhenKeyBelongsToAnotherGameShouldThrowConflictExceptionAndNotWriteOutbox()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var existingGameId = Guid.NewGuid();

        var existingGame = new Game
        {
            Id = existingGameId,
            Name = "Old Halo",
            Key = "old-halo",
            Description = "old",
            Price = 10,
            UnitInStock = 1,
            Discount = 0,
            PublisherId = publisherId,
            Version = 1,
        };

        var conflictingGame = new Game
        {
            Id = Guid.NewGuid(),
            Name = "Other Game",
            Key = "halo",
            Description = "other",
            Price = 20,
            UnitInStock = 2,
            Discount = 0,
            PublisherId = publisherId,
            Version = 1,
        };

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        SetupValidationMocks(
            gameRepository,
            publisherId);

        gameRepository
            .Setup(x => x.GetByIdWithDetailsAsync(existingGameId))
            .ReturnsAsync(existingGame);

        gameRepository
            .Setup(x => x.GetByKeyAsync("halo"))
            .ReturnsAsync(conflictingGame);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var dto = new UpdateGameDto
        {
            Id = existingGameId,
            Name = "Halo",
            Key = "halo",
            Description = "new",
            Price = 15,
            UnitInStock = 3,
            Discount = 0,
            PublisherId = publisherId,
            Genres = [Guid.NewGuid()],
            Platforms = [Guid.NewGuid()],
        };

        await Assert.ThrowsAsync<ConflictException>(() => sut.UpdateGameAsync(dto));

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        gameRepository.Verify(
            x => x.UpdateAsync(It.IsAny<Game>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteByKeyAsyncWhenGameDoesNotExistShouldThrowNotFoundException()
    {
        using var dbContext = CreateDbContext();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.DeleteByKeyAsync("missing"));

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsyncWhenInputIsInvalidShouldThrowValidationExceptionBeforeRepositoryExistenceChecks()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var input = new CreateGameDto
        {
            Name = " ",
            Key = " ",
            Description = "invalid",
            Price = 0,
            UnitInStock = -1,
            Discount = 0,
            PublisherId = publisherId,
            GenreIds = [genreId],
            PlatformIds = [platformId],
        };

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(input));

        gameRepository.Verify(
            x => x.PublisherExistsAsync(It.IsAny<Guid>()),
            Times.Never);

        gameRepository.Verify(
            x => x.GenresExistAsync(It.IsAny<IEnumerable<Guid>>()),
            Times.Never);

        gameRepository.Verify(
            x => x.PlatformsExistAsync(It.IsAny<IEnumerable<Guid>>()),
            Times.Never);

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsyncWhenPublisherDoesNotExistShouldThrowValidationExceptionAndNotWriteOutbox()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        gameRepository
            .Setup(x => x.PublisherExistsAsync(publisherId))
            .ReturnsAsync(false);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var input = new CreateGameDto
        {
            Name = "Halo",
            Key = "halo",
            Description = "test",
            Price = 10,
            UnitInStock = 1,
            Discount = 0,
            PublisherId = publisherId,
            GenreIds = [genreId],
            PlatformIds = [platformId],
        };

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(input));

        gameRepository.Verify(
            x => x.GenresExistAsync(It.IsAny<IEnumerable<Guid>>()),
            Times.Never);

        gameRepository.Verify(
            x => x.PlatformsExistAsync(It.IsAny<IEnumerable<Guid>>()),
            Times.Never);

        gameRepository.Verify(
            x => x.AddAsync(It.IsAny<Game>()),
            Times.Never);

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsyncWhenGenresDoNotExistShouldThrowValidationExceptionAndNotWriteOutbox()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        gameRepository
            .Setup(x => x.PublisherExistsAsync(publisherId))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.GenresExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(false);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var input = new CreateGameDto
        {
            Name = "Halo",
            Key = "halo",
            Description = "test",
            Price = 10,
            UnitInStock = 1,
            Discount = 0,
            PublisherId = publisherId,
            GenreIds = [genreId],
            PlatformIds = [platformId],
        };

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(input));

        gameRepository.Verify(
            x => x.PlatformsExistAsync(It.IsAny<IEnumerable<Guid>>()),
            Times.Never);

        gameRepository.Verify(
            x => x.AddAsync(It.IsAny<Game>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsyncWhenPlatformsDoNotExistShouldThrowValidationExceptionAndNotWriteOutbox()
    {
        using var dbContext = CreateDbContext();

        var publisherId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        gameRepository
            .Setup(x => x.PublisherExistsAsync(publisherId))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.GenresExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(true);

        gameRepository
            .Setup(x => x.PlatformsExistAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(false);

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        var input = new CreateGameDto
        {
            Name = "Halo",
            Key = "halo",
            Description = "test",
            Price = 10,
            UnitInStock = 1,
            Discount = 0,
            PublisherId = publisherId,
            GenreIds = [genreId],
            PlatformIds = [platformId],
        };

        await Assert.ThrowsAsync<ValidationException>(() => sut.CreateAsync(input));

        gameRepository.Verify(
            x => x.AddAsync(It.IsAny<Game>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task IncrementViewAsyncWhenGameDoesNotExistShouldDoNothing()
    {
        using var dbContext = CreateDbContext();

        var gameRepository = new Mock<IGameRepository>();
        var outboxWriter = new Mock<IOutboxWriter>();

        var sut = CreateSut(
            gameRepository,
            outboxWriter,
            dbContext);

        await sut.IncrementViewAsync(Guid.NewGuid());

        outboxWriter.Verify(
            x => x.AddAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        gameRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static void SeedLookups(
        GameStoreDbContext dbContext,
        Guid genre1,
        Guid genre2,
        Guid platform1,
        Guid platform2)
    {
        dbContext.Genre.AddRange(
            new Genre
            {
                Id = genre1,
                Name = "Action",
            },
            new Genre
            {
                Id = genre2,
                Name = "RPG",
            });

        dbContext.Platform.AddRange(
            new Platform
            {
                Id = platform1,
                Type = "PC",
            },
            new Platform
            {
                Id = platform2,
                Type = "Xbox",
            });

        dbContext.SaveChanges();
    }

    private static void SetupValidationMocks(
        Mock<IGameRepository> gameRepository,
        Guid publisherId)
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

    private static GameStoreDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new GameStoreDbContext(options);
    }

    private static GameEngine CreateSut(
    Mock<IGameRepository> gameRepository,
    Mock<IOutboxWriter> outboxWriter,
    GameStoreDbContext dbContext,
    Mock<IImageStorageService>? imageStorage = null,
    IMemoryCache? cache = null)
    {
        imageStorage ??= new Mock<IImageStorageService>();
        cache ??= new MemoryCache(new MemoryCacheOptions());

        return new GameEngine(
            gameRepository.Object,
            null!,
            Mock.Of<IGamePaginationStep>(),
            outboxWriter.Object,
            imageStorage.Object,
            dbContext,
            cache);
    }
}