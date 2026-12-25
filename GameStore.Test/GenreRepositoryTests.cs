using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Repository;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GameStore.Test;

public class GenreRepositoryTests
{
    private static GameStoreDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new GameStoreDbContext(options);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnGenre_WhenGenreExists()
    {
        // Arrange
        using var context = CreateContext();
        var genre = new Genre { Id = Guid.NewGuid(), Name = "RPG" };
        context.Genre.Add(genre);
        await context.SaveChangesAsync();
        var repository = new GenreRepository(context);

        // Act
        var result = await repository.GetByIdAsync(genre.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("RPG", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenGenreDoesNotExist()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new GenreRepository(context);

        // Act
        var result = await repository.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllGenresAsync_ShouldReturnAllGenres()
    {
        // Arrange
        using var context = CreateContext();
        context.Genre.Add(new Genre { Id = Guid.NewGuid(), Name = "Action" });
        context.Genre.Add(new Genre { Id = Guid.NewGuid(), Name = "Adventure" });
        await context.SaveChangesAsync();
        var repository = new GenreRepository(context);

        // Act
        var result = await repository.GetAllGenresAsync();

        // Assert
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task AddAsync_ShouldAddGenreSuccessfully()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new GenreRepository(context);
        var newGenre = new Genre { Id = Guid.NewGuid(), Name = "Strategy" };

        // Act
        await repository.AddAsync(newGenre);
        var result = await repository.GetByIdAsync(newGenre.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Strategy", result.Name);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenGenreNotFound()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new GenreRepository(context);

        // Act
        var result = await repository.DeleteAsync(Guid.NewGuid());

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveGenre_WhenGenreExists()
    {
        // Arrange
        using var context = CreateContext();
        var genre = new Genre { Id = Guid.NewGuid(), Name = "DeleteMe" };
        context.Genre.Add(genre);
        await context.SaveChangesAsync();
        var repository = new GenreRepository(context);

        // Act
        var result = await repository.DeleteAsync(genre.Id);

        // Assert
        Assert.True(result);
        Assert.Null(await repository.GetByIdAsync(genre.Id));
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateGenreName()
    {
        // Arrange
        using var context = CreateContext();
        var genre = new Genre { Id = Guid.NewGuid(), Name = "Old Name" };
        context.Genre.Add(genre);
        await context.SaveChangesAsync();
        var repository = new GenreRepository(context);

        // Act
        genre.Name = "Updated Name";
        await repository.UpdateAsync(genre);
        var updated = await repository.GetByIdAsync(genre.Id);

        // Assert
        Assert.Equal("Updated Name", updated.Name);
    }

    [Fact]
    public async Task GetByParentIdAsync_ShouldReturnGenres_WhenParentExists()
    {
        // Arrange
        using var context = CreateContext();
        var parentId = Guid.NewGuid();
        var genre = new Genre { Id = Guid.NewGuid(), Name = "Child Genre", ParentGenreId = parentId };
        context.Genre.Add(genre);
        await context.SaveChangesAsync();
        var repository = new GenreRepository(context);

        // Act
        var result = await repository.GetByParentIdAsync(parentId);

        // Assert
        Assert.Single(result);
        Assert.Equal("Child Genre", result.First().Name);
    }

    [Fact]
    public async Task GetByParentIdAsync_ShouldReturnEmpty_WhenNoChildGenresExist()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new GenreRepository(context);

        // Act
        var result = await repository.GetByParentIdAsync(Guid.NewGuid());

        // Assert
        Assert.Empty(result);
    }
}