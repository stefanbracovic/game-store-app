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

public class PlatformRepositoryTests
{
    private static GameStoreDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new GameStoreDbContext(options);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnPlatform_WhenPlatformExists()
    {
        // Arrange
        using var context = CreateContext();
        var platform = new Platform { Id = Guid.NewGuid(), Type = "PC" };
        context.Platform.Add(platform);
        await context.SaveChangesAsync();
        var repository = new PlatformRepository(context);

        // Act
        var result = await repository.GetByIdAsync(platform.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("PC", result.Type);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenPlatformDoesNotExist()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new PlatformRepository(context);

        // Act
        var result = await repository.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllPlatformsAsync_ShouldReturnAllPlatforms()
    {
        // Arrange
        using var context = CreateContext();
        context.Platform.Add(new Platform { Id = Guid.NewGuid(), Type = "Xbox" });
        context.Platform.Add(new Platform { Id = Guid.NewGuid(), Type = "PlayStation" });
        await context.SaveChangesAsync();
        var repository = new PlatformRepository(context);

        // Act
        var result = await repository.GetAllPlatformsAsync();

        // Assert
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task ExistsByTypeAsync_ShouldReturnTrue_WhenPlatformExists()
    {
        // Arrange
        using var context = CreateContext();
        var platform = new Platform { Id = Guid.NewGuid(), Type = "Switch" };
        context.Platform.Add(platform);
        await context.SaveChangesAsync();
        var repository = new PlatformRepository(context);

        // Act
        var exists = await repository.ExistsByTypeAsync("Switch");

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsByTypeAsync_ShouldReturnFalse_WhenPlatformDoesNotExist()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new PlatformRepository(context);

        // Act
        var exists = await repository.ExistsByTypeAsync("NonExistent");

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task AddAsync_ShouldAddPlatformSuccessfully()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new PlatformRepository(context);
        var newPlatform = new Platform { Id = Guid.NewGuid(), Type = "Mobile" };

        // Act
        await repository.AddAsync(newPlatform);
        var result = await repository.GetByIdAsync(newPlatform.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Mobile", result.Type);
    }

    [Fact]
    public async Task DeleteByIdAsync_ShouldReturnFalse_WhenPlatformNotFound()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new PlatformRepository(context);

        // Act
        var result = await repository.DeleteByIdAsync(Guid.NewGuid());

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task DeleteByIdAsync_ShouldRemovePlatform_WhenPlatformExists()
    {
        // Arrange
        using var context = CreateContext();
        var platform = new Platform { Id = Guid.NewGuid(), Type = "VR" };
        context.Platform.Add(platform);
        await context.SaveChangesAsync();
        var repository = new PlatformRepository(context);

        // Act
        var result = await repository.DeleteByIdAsync(platform.Id);

        // Assert
        Assert.True(result);
        Assert.Null(await repository.GetByIdAsync(platform.Id));
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdatePlatformType()
    {
        // Arrange
        using var context = CreateContext();
        var platform = new Platform { Id = Guid.NewGuid(), Type = "OldType" };
        context.Platform.Add(platform);
        await context.SaveChangesAsync();
        var repository = new PlatformRepository(context);

        // Act
        platform.Type = "UpdatedType";
        await repository.UpdateAsync(platform);
        var updated = await repository.GetByIdAsync(platform.Id);

        // Assert
        Assert.Equal("UpdatedType", updated.Type);
    }
}