using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace GameStore.Test;

public class PlatformEngineTests
{
    [Fact]
    public async Task GetByIdAsync_PlatformExists_ReturnsDto()
    {
        var platformId = Guid.NewGuid();

        var repoMock = new Mock<IPlatformRepository>();
        repoMock.Setup(r => r.GetByIdAsync(platformId))
            .ReturnsAsync(new Platform { Id = platformId, Type = "PC" });

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var result = await engine.GetByIdAsync(platformId);

        Assert.NotNull(result);
        Assert.Equal("PC", result.Type);
        repoMock.Verify(r => r.GetByIdAsync(platformId), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_PlatformNotFound_ReturnsNull()
    {
        var repoMock = new Mock<IPlatformRepository>();
        repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Platform?)null);

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var result = await engine.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllPlatformsAsync_RepositoryHasPlatforms_ReturnsDtos()
    {
        var platforms = new List<Platform>
    {
        new() { Id = Guid.NewGuid(), Type = "Xbox" },
        new() { Id = Guid.NewGuid(), Type = "PlayStation" },
    };

        var repoMock = new Mock<IPlatformRepository>();
        repoMock.Setup(r => r.GetAllPlatformsAsync())
            .ReturnsAsync(platforms);

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var result = await engine.GetAllPlatformsAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, p => p.Type == "Xbox");
        Assert.Contains(result, p => p.Type == "PlayStation");
    }

    [Fact]
    public async Task CreateAsync_PlatformDoesNotExist_AddsPlatformAndReturnsDto()
    {
        var repoMock = new Mock<IPlatformRepository>();
        repoMock.Setup(r => r.ExistsByTypeAsync("Mobile"))
            .ReturnsAsync(false);
        repoMock.Setup(r => r.AddAsync(It.IsAny<Platform>()))
            .Returns(Task.CompletedTask);

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var input = new CreatePlatformDto { Type = "Mobile" };

        var result = await engine.CreateAsync(input);

        Assert.NotNull(result);
        Assert.Equal("Mobile", result.Type);
        repoMock.Verify(r => r.AddAsync(It.IsAny<Platform>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_PlatformAlreadyExists_ThrowsConflictException()
    {
        var repoMock = new Mock<IPlatformRepository>();
        repoMock.Setup(r => r.ExistsByTypeAsync("PC"))
            .ReturnsAsync(true);

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var input = new CreatePlatformDto { Type = "PC" };

        await Assert.ThrowsAsync<Engine.Exceptions.ConflictException>(
            () => engine.CreateAsync(input));
    }

    [Fact]
    public async Task DeleteAsync_RepositoryReturnsTrue_ReturnsTrue()
    {
        var platformId = Guid.NewGuid();

        var platform = new Platform
        {
            Id = platformId,
            Type = "PC",
            Version = 1,
        };

        var repoMock = new Mock<IPlatformRepository>();

        repoMock.Setup(r => r.GetByIdAsync(platformId))
                .ReturnsAsync(platform);

        repoMock.Setup(r => r.DeleteByIdAsync(platformId))
                .ReturnsAsync(true);

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var result = await engine.DeleteAsync(platformId);

        Assert.True(result);
    }

    [Fact]
    public async Task DeleteAsync_RepositoryReturnsFalse_ReturnsFalse()
    {
        var repoMock = new Mock<IPlatformRepository>();
        repoMock.Setup(r => r.DeleteByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(false);

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var result = await engine.DeleteAsync(Guid.NewGuid());

        Assert.False(result);
    }

    [Fact]
    public async Task UpdatePlatformAsync_PlatformExists_UpdatesAndReturnsDto()
    {
        var platformId = Guid.NewGuid();

        var repoMock = new Mock<IPlatformRepository>();
        repoMock.Setup(r => r.GetByIdAsync(platformId))
            .ReturnsAsync(new Platform { Id = platformId, Type = "OldType" });
        repoMock.Setup(r => r.UpdateAsync(It.IsAny<Platform>()))
            .Returns(Task.CompletedTask);

        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GameStoreDbContext(options);

        var engine = new PlatformEngine(
            repoMock.Object,
            outboxWriterMock.Object,
            dbContext);

        var dto = new UpdatePlatformDto { Id = platformId, Type = "UpdatedType" };

        var result = await engine.UpdatePlatformAsync(dto);

        Assert.Equal("UpdatedType", result.Type);
        repoMock.Verify(r => r.UpdateAsync(It.IsAny<Platform>()), Times.Once);
    }
}