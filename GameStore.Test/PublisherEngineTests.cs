using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Engine.Exceptions;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace GameStore.Test;

public class PublisherEngineTests
{
    private readonly Mock<IPublisherRepository> _mockRepo;
    private readonly PublisherEngine _engine;

    public PublisherEngineTests()
    {
        _mockRepo = new Mock<IPublisherRepository>();
        var mockGameRepo = new Mock<IGameRepository>();
        var outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var dbContext = new GameStoreDbContext(options);

        _engine = new PublisherEngine(
            _mockRepo.Object,
            mockGameRepo.Object,
            outboxWriterMock.Object,
            dbContext);
    }

    [Fact]
    public async Task CreatePublisherAsync_ValidInput_ReturnsPublisherDto()
    {
        // Arrange
        var input = new CreatePublisherDto
        {
            CompanyName = "Test Company",
            HomePage = "http://test.com",
            Description = "Test Description",
        };

        _mockRepo.Setup(r => r.GetByCompanyNameAsync(input.CompanyName))
                 .ReturnsAsync((Publisher?)null);
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<Publisher>()))
                 .Returns(Task.CompletedTask);

        // Act
        var result = await _engine.CreatePublisherAsync(input);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(input.CompanyName, result.CompanyName);
        Assert.Equal(input.HomePage, result.HomePage);
        Assert.Equal(input.Description, result.Description);
        _mockRepo.Verify(r => r.AddAsync(It.IsAny<Publisher>()), Times.Once);
    }

    [Fact]
    public async Task GetPublisherByIdAsync_ValidId_ReturnsPublisherDto()
    {
        var publisher = new Publisher
        {
            Id = Guid.NewGuid(),
            CompanyName = "Test Company",
            HomePage = "http://test.com",
            Description = "Test Description",
        };

        _mockRepo.Setup(r => r.GetByIdAsync(publisher.Id))
                 .ReturnsAsync(publisher);

        var result = await _engine.GetPublisherByIdAsync(publisher.Id);

        Assert.NotNull(result);
        Assert.Equal(publisher.CompanyName, result.CompanyName);
    }

    [Fact]
    public async Task GetPublisherByCompanyNameAsync_ValidName_ReturnsPublisherDto()
    {
        var publisher = new Publisher
        {
            Id = Guid.NewGuid(),
            CompanyName = "Test Company",
            HomePage = "http://test.com",
            Description = "Test Description",
        };

        _mockRepo.Setup(r => r.GetByCompanyNameAsync(publisher.CompanyName))
                 .ReturnsAsync(publisher);

        var result = await _engine.GetPublisherByCompanyNameAsync(publisher.CompanyName);

        Assert.NotNull(result);
        Assert.Equal(publisher.Id, result.Id);
    }

    [Fact]
    public async Task GetAllPublisherAsync_ReturnsListOfPublisherDto()
    {
        var publishers = new List<Publisher>
        {
            new() { Id = Guid.NewGuid(), CompanyName = "Company1", HomePage = "http://c1.com", Description = "Desc1" },
            new() { Id = Guid.NewGuid(), CompanyName = "Company2", HomePage = "http://c2.com", Description = "Desc2" },
        };

        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(publishers);

        var result = await _engine.GetAllPublisherAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, p => p.CompanyName == "Company1");
    }

    [Fact]
    public async Task UpdatePublisherAsync_ValidInput_ReturnsUpdatedPublisherDto()
    {
        var publisher = new Publisher
        {
            Id = Guid.NewGuid(),
            CompanyName = "Old Name",
            HomePage = "http://old.com",
            Description = "Old Desc",
        };

        var dto = new UpdatePublisherDto
        {
            Id = publisher.Id,
            CompanyName = "New Name",
            HomePage = "http://new.com",
            Description = "New Desc",
        };

        _mockRepo.Setup(r => r.GetByCompanyNameAsync(dto.CompanyName))
                 .ReturnsAsync((Publisher?)null);
        _mockRepo.Setup(r => r.GetByIdAsync(dto.Id))
                 .ReturnsAsync(publisher);
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<Publisher>()))
                 .Returns(Task.CompletedTask);

        var result = await _engine.UpdatePublisherAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(dto.CompanyName, result.CompanyName);
        Assert.Equal(dto.HomePage, result.HomePage);
        Assert.Equal(dto.Description, result.Description);
    }

    [Fact]
    public async Task DeletePublisherAsync_ValidId_ReturnsTrue()
    {
        var publisher = new Publisher
        {
            Id = Guid.NewGuid(),
            CompanyName = "Test Company",
        };

        _mockRepo.Setup(r => r.GetByIdAsync(publisher.Id))
                 .ReturnsAsync(publisher);
        _mockRepo.Setup(r => r.DeleteAsync(publisher.Id))
                 .Returns(Task.CompletedTask);

        var result = await _engine.DeletePublisherAsync(publisher.Id);

        Assert.True(result);
        _mockRepo.Verify(r => r.DeleteAsync(publisher.Id), Times.Once);
    }

    [Fact]
    public async Task GetGamesByPublisherNameAsync_ValidName_ReturnsGameDtos()
    {
        var publisher = new Publisher
        {
            Id = Guid.NewGuid(),
            CompanyName = "Test Company",
        };

        var games = new List<Game>
        {
            new() { Id = Guid.NewGuid(), Name = "Game1", Key = "g1", Description = "Desc1", Price = 10, Discount = 1, UnitInStock = 5 },
            new() { Id = Guid.NewGuid(), Name = "Game2", Key = "g2", Description = "Desc2", Price = 20, Discount = 2, UnitInStock = 10 },
        };

        _mockRepo.Setup(r => r.GetByCompanyNameAsync(publisher.CompanyName))
                 .ReturnsAsync(publisher);
        _mockRepo.Setup(r => r.GetGamesByPublisherNameAsync(publisher.CompanyName))
                 .ReturnsAsync(games);

        var result = await _engine.GetGamesByPublisherNameAsync(publisher.CompanyName);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, g => g.Name == "Game1");
    }

    [Fact]
    public async Task CreatePublisherAsync_DuplicateCompanyName_ThrowsConflictException()
    {
        var input = new CreatePublisherDto
        {
            CompanyName = "Duplicate",
            HomePage = "http://dup.com",
            Description = "Dup Desc",
        };

        _mockRepo.Setup(r => r.GetByCompanyNameAsync(input.CompanyName))
                 .ReturnsAsync(new Publisher { Id = Guid.NewGuid(), CompanyName = input.CompanyName });

        await Assert.ThrowsAsync<ConflictException>(() => _engine.CreatePublisherAsync(input));
    }

    [Fact]
    public async Task UpdatePublisherAsync_MissingFields_ThrowsValidationDomainException()
    {
        var dto = new UpdatePublisherDto
        {
            Id = Guid.NewGuid(),
            CompanyName = string.Empty,
            HomePage = "http://new.com",
            Description = "New Desc",
        };

        await Assert.ThrowsAsync<ValidationDomainException>(() => _engine.UpdatePublisherAsync(dto));
    }

    [Fact]
    public async Task UpdatePublisherAsync_DuplicateCompanyName_ThrowsConflictException()
    {
        var existing = new Publisher { Id = Guid.NewGuid(), CompanyName = "Existing" };
        var dto = new UpdatePublisherDto
        {
            Id = Guid.NewGuid(),
            CompanyName = "Existing",
            HomePage = "http://new.com",
            Description = "New Desc",
        };

        _mockRepo.Setup(r => r.GetByCompanyNameAsync(dto.CompanyName))
                 .ReturnsAsync(existing);

        await Assert.ThrowsAsync<ConflictException>(() => _engine.UpdatePublisherAsync(dto));
    }

    [Fact]
    public async Task UpdatePublisherAsync_PublisherNotFound_ThrowsNotFoundException()
    {
        var dto = new UpdatePublisherDto
        {
            Id = Guid.NewGuid(),
            CompanyName = "New Name",
            HomePage = "http://new.com",
            Description = "New Desc",
        };

        _mockRepo.Setup(r => r.GetByCompanyNameAsync(dto.CompanyName))
                 .ReturnsAsync((Publisher?)null);
        _mockRepo.Setup(r => r.GetByIdAsync(dto.Id))
                 .ReturnsAsync((Publisher?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _engine.UpdatePublisherAsync(dto));
    }

    [Fact]
    public async Task DeletePublisherAsync_PublisherNotFound_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync((Publisher?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _engine.DeletePublisherAsync(id));
    }

    [Fact]
    public async Task GetPublisherByIdAsync_NotFound_ReturnsNull()
    {
        var id = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync((Publisher?)null);

        var result = await _engine.GetPublisherByIdAsync(id);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetPublisherByCompanyNameAsync_NotFound_ReturnsNull()
    {
        _mockRepo.Setup(r => r.GetByCompanyNameAsync("Unknown"))
                 .ReturnsAsync((Publisher?)null);

        var result = await _engine.GetPublisherByCompanyNameAsync("Unknown");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetGamesByPublisherNameAsync_PublisherNotFound_ReturnsEmptyList()
    {
        _mockRepo.Setup(r => r.GetByCompanyNameAsync("Unknown"))
                 .ReturnsAsync((Publisher?)null);

        var result = await _engine.GetGamesByPublisherNameAsync("Unknown");

        Assert.Empty(result);
    }
}
