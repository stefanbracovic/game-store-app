using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class PlatformControllerTests
{
    [Fact]
    public async Task GetById_PlatformExists_ReturnsOkWithDto()
    {
        // Arrange
        var platformId = Guid.NewGuid();
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>();

        mockPlatformEngine.Setup(e => e.GetByIdAsync(platformId))
            .ReturnsAsync(new PlatformDto { Id = platformId, Type = "PC" });

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object);

        // Act
        var result = await controller.GetById(platformId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<PlatformDto>(okResult.Value);
        Assert.Equal("PC", dto.Type);
    }

    [Fact]
    public async Task GetById_PlatformNotFound_ReturnsNotFound()
    {
        // Arrange
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>(); // <-- add this

        mockPlatformEngine.Setup(e => e.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((PlatformDto?)null);

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object); // <-- pass both

        // Act
        var result = await controller.GetById(Guid.NewGuid());

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetAllPlatforms_HasPlatforms_ReturnsOkWithDtos()
    {
        // Arrange
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>();

        mockPlatformEngine.Setup(e => e.GetAllPlatformsAsync())
            .ReturnsAsync([new() { Id = Guid.NewGuid(), Type = "Xbox" }]);

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object);

        // Act
        var result = await controller.GetAllPlatforms();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dtos = Assert.IsType<List<PlatformDto>>(okResult.Value);
        Assert.Single(dtos);
        Assert.Equal("Xbox", dtos[0].Type);
    }

    [Fact]
    public async Task Delete_PlatformDeleted_ReturnsNoContent()
    {
        // Arrange
        var platformId = Guid.NewGuid();
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>();

        mockPlatformEngine.Setup(e => e.DeleteAsync(platformId))
            .ReturnsAsync(true);

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object);

        // Act
        var result = await controller.Delete(platformId);

        // Assert
        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_PlatformNotFound_ReturnsNotFound()
    {
        // Arrange
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>();

        mockPlatformEngine.Setup(e => e.DeleteAsync(It.IsAny<Guid>()))
            .ReturnsAsync(false);

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object);

        // Act
        var result = await controller.Delete(Guid.NewGuid());

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdatePlatform_ValidRequest_ReturnsOkWithDto()
    {
        // Arrange
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>();

        mockPlatformEngine.Setup(e => e.UpdatePlatformAsync(It.IsAny<UpdatePlatformDto>()))
            .ReturnsAsync(new PlatformDto { Id = Guid.NewGuid(), Type = "UpdatedType" });

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object);

        var request = new UpdatePlatformRequest
        {
            Platform = new UpdatePlatformDto { Id = Guid.NewGuid(), Type = "UpdatedType" },
        };

        // Act
        var result = await controller.UpdatePlatform(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<PlatformDto>(okResult.Value);
        Assert.Equal("UpdatedType", dto.Type);
    }

    [Fact]
    public async Task CreatePlatform_ValidRequest_ReturnsCreatedAtAction()
    {
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>();

        mockPlatformEngine.Setup(e => e.CreateAsync(It.IsAny<CreatePlatformDto>()))
            .ReturnsAsync(new PlatformDto { Id = Guid.NewGuid(), Type = "Mobile" });

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object);

        var request = new CreatePlatformRequest
        {
            Platform = new CreatePlatformDto { Type = "Mobile" },
        };

        var result = await controller.CreatePlatform(request);

        var created = Assert.IsType<CreatedResult>(result);
        var dto = Assert.IsType<PlatformDto>(created.Value);
        Assert.Equal("Mobile", dto.Type);
    }
}