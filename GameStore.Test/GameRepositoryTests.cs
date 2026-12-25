using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using Moq;
using Xunit;

namespace GameStore.Test;

public class GameRepositoryTests
{
    private static GameStoreDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new GameStoreDbContext(options);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnGame_WhenGameExists()
    {
        // Arrange
        using var context = CreateContext();
        var game = new Game { Id = Guid.NewGuid(), Key = "test-key", Name = "Test Game" };
        context.Game.Add(game);
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetByIdAsync(game.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(game.Id, result.Id);
    }

    [Fact]
    public async Task GetByKeyAsync_ShouldReturnNull_WhenGameDoesNotExist()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetByKeyAsync("missing-key");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllGamesAsync_ShouldReturnAllGames()
    {
        // Arrange
        using var context = CreateContext();
        context.Game.Add(new Game { Id = Guid.NewGuid(), Key = "key1", Name = "Game1" });
        context.Game.Add(new Game { Id = Guid.NewGuid(), Key = "key2", Name = "Game2" });
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetAllGamesAsync();

        // Assert
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task AddAsync_ShouldAddGameSuccessfully()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new GameRepository(context);
        var newGame = new Game
        {
            Id = Guid.NewGuid(),
            Key = "new-key",
            Name = "New Game",
            Price = 10,
            UnitInStock = 5,
            Discount = 0,
            PublisherId = Guid.NewGuid(),
        };

        // Act
        await repository.AddAsync(newGame);
        await repository.SaveChangesAsync();
        var result = await repository.GetByKeyAsync("new-key");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("New Game", result!.Name);
    }

    [Fact]
    public async Task DeleteByKeyAsync_ShouldReturnFalse_WhenGameNotFound()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.DeleteByKeyAsync("invalid-key");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateGameName()
    {
        // Arrange
        using var context = CreateContext();
        var game = new Game { Id = Guid.NewGuid(), Key = "update-key", Name = "Old Name" };
        context.Game.Add(game);
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        game.Name = "Updated Name";
        await repository.UpdateAsync(game);
        var updated = await repository.GetByKeyAsync("update-key");

        // Assert
        Assert.Equal("Updated Name", updated.Name);
    }

    [Fact]
    public async Task GetTotalGamesCountAsync_ShouldReturnCorrectCount()
    {
        // Arrange
        using var context = CreateContext();
        context.Game.Add(new Game { Id = Guid.NewGuid(), Key = "count-key", Name = "Count Game" });
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var count = await repository.GetTotalGamesCountAsync();

        // Assert
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task GetByIdWithRelationsAsync_ShouldReturnGameWithRelations()
    {
        // Arrange
        using var context = CreateContext();
        var platform = new Platform { Id = Guid.NewGuid(), Type = "PC" };
        var genre = new Genre { Id = Guid.NewGuid(), Name = "RPG" };
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "rel-key",
            Name = "Relational Game",
            GamePlatforms = [new GamePlatform { Platform = platform }],
            GameGenres = [new GameGenre { Genre = genre }],
        };
        context.Game.Add(game);
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetByIdWithRelationsAsync(game.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.GamePlatforms);
        Assert.Single(result.GameGenres);
    }

    [Fact]
    public async Task GetPlatformsByGameKeyAsync_ShouldReturnPlatforms()
    {
        // Arrange
        using var context = CreateContext();
        var platform = new Platform { Id = Guid.NewGuid(), Type = "Xbox" };
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "plat-key",
            Name = "Platform Game",
            GamePlatforms = [new GamePlatform { Platform = platform }],
        };
        context.Game.Add(game);
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetPlatformsByGameKeyAsync("plat-key");

        // Assert
        Assert.Single(result);
        Assert.Equal("Xbox", result.First().Type);
    }

    [Fact]
    public async Task GetGenresByGameKeyAsync_ShouldReturnGenres()
    {
        // Arrange
        using var context = CreateContext();
        var genre = new Genre { Id = Guid.NewGuid(), Name = "Action" };
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "genre-key",
            Name = "Genre Game",
            GameGenres = [new GameGenre { Genre = genre }],
        };
        context.Game.Add(game);
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetGenresByGameKeyAsync("genre-key");

        // Assert
        Assert.Single(result);
        Assert.Equal("Action", result.First().Name);
    }

    [Fact]
    public async Task GetGamesByGenreIdAsync_ShouldReturnGames()
    {
        // Arrange
        using var context = CreateContext();
        var genre = new Genre { Id = Guid.NewGuid(), Name = "Adventure" };
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "genre-id-key",
            Name = "GenreId Game",
            GameGenres = [new GameGenre { GenreId = genre.Id, Genre = genre }],
        };
        context.Game.Add(game);
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetGamesByGenreIdAsync(genre.Id);

        // Assert
        Assert.Single(result);
        Assert.Equal("GenreId Game", result.First().Name);
    }

    [Fact]
    public async Task GetGamesByPlatformIdAsync_ShouldReturnGames()
    {
        // Arrange
        using var context = CreateContext();
        var platform = new Platform { Id = Guid.NewGuid(), Type = "Switch" };
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "plat-id-key",
            Name = "PlatformId Game",
            GamePlatforms = [new GamePlatform { PlatformId = platform.Id, Platform = platform }],
        };
        context.Game.Add(game);
        await context.SaveChangesAsync();
        var repository = new GameRepository(context);

        // Act
        var result = await repository.GetGamesByPlatformIdAsync(platform.Id);

        // Assert
        Assert.Single(result);
        Assert.Equal("PlatformId Game", result.First().Name);
    }
}