using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Engine.Engine.QueryPipeline;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace GameStore.Test;

#pragma warning disable S3881
public class GenreEngineTests : IDisposable
#pragma warning restore S3881
{
    private readonly Mock<IGenreRepository> _repoMock;
    private readonly Mock<IGameRepository> _gameRepoMock;
    private readonly Mock<IOutboxWriter> _outboxWriterMock;
    private readonly GameStoreDbContext _dbContext;
    private readonly GenreEngine _engine;

    public GenreEngineTests()
    {
        _repoMock = new Mock<IGenreRepository>();
        _gameRepoMock = new Mock<IGameRepository>();
        _outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new GameStoreDbContext(options);

        _engine = new GenreEngine(
            _repoMock.Object,
            _gameRepoMock.Object,
            _outboxWriterMock.Object,
            _dbContext);
    }

    [Fact]
    public async Task GetByIdAsync_GenreExists_ReturnsDto()
    {
        var genreId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(genreId))
            .ReturnsAsync(new Genre { Id = genreId, Name = "RPG", ParentGenreId = null });

        var result = await _engine.GetByIdAsync(genreId);

        Assert.NotNull(result);
        Assert.Equal("RPG", result.Name);
        _repoMock.Verify(r => r.GetByIdAsync(genreId), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_GenreNotFound_ReturnsNull()
    {
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Genre?)null);

        var result = await _engine.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllGenresAsync_RepositoryHasGenres_ReturnsDtos()
    {
        var genres = new List<Genre>
        {
            new() { Id = Guid.NewGuid(), Name = "Action" },
            new() { Id = Guid.NewGuid(), Name = "Adventure" },
        };

        _repoMock.Setup(r => r.GetAllGenresAsync())
            .ReturnsAsync(genres);

        var result = await _engine.GetAllGenresAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, g => g.Name == "Action");
        Assert.Contains(result, g => g.Name == "Adventure");
    }

    [Fact]
    public async Task CreateAsync_ValidInput_AddsGenreAndReturnsDto()
    {
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Genre>()))
            .Returns(Task.CompletedTask);

        var input = new CreateGenreDto { Name = "New Genre", ParentGenreId = null };

        var result = await _engine.CreateAsync(input);

        Assert.NotNull(result);
        Assert.Equal("New Genre", result.Name);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Genre>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_RepositoryReturnsTrue_ReturnsTrue()
    {
        var genreId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(genreId))
            .ReturnsAsync(new Genre { Id = genreId, Name = "ToDelete" });
        _repoMock.Setup(r => r.GetByParentIdAsync(genreId))
            .ReturnsAsync([]);
        _repoMock.Setup(r => r.DeleteAsync(genreId))
            .ReturnsAsync(true);

        var result = await _engine.DeleteAsync(genreId);

        Assert.True(result);
    }

    [Fact]
    public async Task UpdateGenreAsync_GenreExists_UpdatesAndReturnsDto()
    {
        var genreId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(genreId))
            .ReturnsAsync(new Genre { Id = genreId, Name = "Old Name" });
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Genre>()))
            .Returns(Task.CompletedTask);

        var dto = new UpdateGenreDto { Id = genreId, Name = "Updated Name", ParentGenreId = null };

        var result = await _engine.UpdateGenreAsync(dto);

        Assert.Equal("Updated Name", result.Name);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Genre>()), Times.Once);
    }

    [Fact]
    public async Task UpdateGenreAsync_GenreNotFound_ThrowsNotFoundException()
    {
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Genre?)null);

        var dto = new UpdateGenreDto { Id = Guid.NewGuid(), Name = "Updated", ParentGenreId = null };

        await Assert.ThrowsAsync<NotFoundException>(() => _engine.UpdateGenreAsync(dto));
    }

    [Fact]
    public async Task GetByParentIdAsync_RepositoryReturnsGenres_ReturnsDtos()
    {
        var parentId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByParentIdAsync(parentId))
            .ReturnsAsync([new() { Id = Guid.NewGuid(), Name = "Child", ParentGenreId = parentId }]);

        var result = await _engine.GetByParentIdAsync(parentId);

        Assert.Single(result);
        Assert.Equal("Child", result[0].Name);
        Assert.Equal(parentId, result[0].ParentGenreId);
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ThrowsValidationException()
    {
        var genreRepo = new Mock<IGenreRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var outboxWriterMock = new Mock<IOutboxWriter>();
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var dbContext = new GameStoreDbContext(options);

        var engine = new GenreEngine(
            genreRepo.Object,
            gameRepo.Object,
            outboxWriterMock.Object,
            dbContext);

        await Assert.ThrowsAsync<ValidationException>(() =>
            engine.CreateAsync(new CreateGenreDto { Name = " ", ParentGenreId = null }));
    }

    [Fact]
    public async Task CreateAsync_MissingParent_ThrowsValidationException()
    {
        var genreRepo = new Mock<IGenreRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var outboxWriterMock = new Mock<IOutboxWriter>();
        var parentId = Guid.NewGuid();

        genreRepo.Setup(r => r.GetByIdAsync(parentId)).ReturnsAsync((Genre?)null);

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var dbContext = new GameStoreDbContext(options);

        var engine = new GenreEngine(
            genreRepo.Object,
            gameRepo.Object,
            outboxWriterMock.Object,
            dbContext);

        await Assert.ThrowsAsync<ValidationException>(() =>
            engine.CreateAsync(new CreateGenreDto { Name = "Sports", ParentGenreId = parentId }));
    }

    [Fact]
    public async Task UpdateGenreAsync_SelfParent_ThrowsValidationException()
    {
        var genreRepo = new Mock<IGenreRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var outboxWriterMock = new Mock<IOutboxWriter>();
        var id = Guid.NewGuid();

        genreRepo.Setup(r => r.GetByIdAsync(id))
            .ReturnsAsync(new Genre { Id = id, Name = "Action" });

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var dbContext = new GameStoreDbContext(options);

        var engine = new GenreEngine(
            genreRepo.Object,
            gameRepo.Object,
            outboxWriterMock.Object,
            dbContext);

        await Assert.ThrowsAsync<ValidationException>(() =>
            engine.UpdateGenreAsync(new UpdateGenreDto { Id = id, Name = "Action", ParentGenreId = id.ToString() }));
    }

    [Fact]
    public async Task UpdateGenreAsync_CycleDetected_ThrowsValidationException()
    {
        var genreRepo = new Mock<IGenreRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var outboxWriterMock = new Mock<IOutboxWriter>();

        var genreId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var rootId = Guid.NewGuid();

        genreRepo.SetupSequence(r => r.GetByIdAsync(genreId))
            .ReturnsAsync(new Genre
            {
                Id = genreId,
                Name = "Action",
            })
            .ReturnsAsync(new Genre
            {
                Id = genreId,
                Name = "Action",
                ParentGenreId = Guid.NewGuid(),
            });

        genreRepo.Setup(r => r.GetByIdAsync(parentId))
            .ReturnsAsync(new Genre
            {
                Id = parentId,
                Name = "Shooter",
                ParentGenreId = rootId,
            });

        genreRepo.Setup(r => r.GetByIdAsync(rootId))
            .ReturnsAsync(new Genre
            {
                Id = rootId,
                Name = "Root",
                ParentGenreId = genreId,
            });

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var dbContext = new GameStoreDbContext(options);

        var engine = new GenreEngine(
            genreRepo.Object,
            gameRepo.Object,
            outboxWriterMock.Object,
            dbContext);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            engine.UpdateGenreAsync(new UpdateGenreDto
            {
                Id = genreId,
                Name = "Action",
                ParentGenreId = parentId.ToString(),
            }));

        Assert.Equal("Cyclic reference detected.", ex.Message);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        GC.SuppressFinalize(this);
    }
}