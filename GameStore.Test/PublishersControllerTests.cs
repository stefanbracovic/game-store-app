using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class PublishersControllerTests
{
    private readonly Mock<IPublisherEngine> _mockEngine;
    private readonly PublishersController _controller;

    public PublishersControllerTests()
    {
        _mockEngine = new Mock<IPublisherEngine>();
        _controller = new PublishersController(_mockEngine.Object);
    }

    [Fact]
    public async Task CreatePublisher_InvalidModel_ReturnsBadRequest()
    {
        // Arrange
        _controller.ModelState.AddModelError("CompanyName", "Required");

        var request = new CreatePublisherRequest
        {
            Publisher = new CreatePublisherDto(), // or whatever property your request wraps
        };

        // Act
        var result = await _controller.CreatePublisher(request);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreatePublisher_DuplicateCompanyName_ReturnsConflict()
    {
        // Arrange
        var dto = new CreatePublisherDto
        {
            CompanyName = "Duplicate Co",
            HomePage = "http://dup.com",
            Description = "Dup Desc",
        };

        var request = new CreatePublisherRequest { Publisher = dto };

        _mockEngine.Setup(e => e.CreatePublisherAsync(dto))
                   .ThrowsAsync(new ConflictException("Publisher with the same company name already exists."));

        // Act
        var result = await _controller.CreatePublisher(request);

        // Assert
        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task DeletePublisher_Success_ReturnsNoContent()
    {
        var id = Guid.NewGuid();
        _mockEngine.Setup(e => e.DeletePublisherAsync(id)).ReturnsAsync(true);

        var result = await _controller.DeletePublisher(id);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task DeletePublisher_NotFound_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _mockEngine.Setup(e => e.DeletePublisherAsync(id))
            .ThrowsAsync(new NotFoundException("Publisher not found."));

        await Assert.ThrowsAsync<NotFoundException>(() => _controller.DeletePublisher(id));
    }

    [Fact]
    public async Task GetPublisherByCompanyName_Found_ReturnsOk()
    {
        _mockEngine.Setup(e => e.GetPublisherByCompanyNameAsync("Valid Co"))
                   .ReturnsAsync(new PublisherDto { Id = Guid.NewGuid(), CompanyName = "Valid Co" });

        var result = await _controller.GetPublisherByCompanyName("Valid Co");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var publisher = Assert.IsType<PublisherDto>(okResult.Value);
        Assert.Equal("Valid Co", publisher.CompanyName);
    }

    [Fact]
    public async Task GetPublisherByCompanyName_NotFound_ReturnsNotFound()
    {
        _mockEngine.Setup(e => e.GetPublisherByCompanyNameAsync("Missing"))
                   .ReturnsAsync((PublisherDto?)null);

        var result = await _controller.GetPublisherByCompanyName("Missing");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetAllPublisher_ReturnsList()
    {
        var publishers = new List<PublisherDto>
        {
            new() { Id = Guid.NewGuid(), CompanyName = "Co1" },
            new() { Id = Guid.NewGuid(), CompanyName = "Co2" },
        };

        _mockEngine.Setup(e => e.GetAllPublisherAsync()).ReturnsAsync(publishers);

        var result = await _controller.GetAllPublisher();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var list = Assert.IsType<List<PublisherDto>>(okResult.Value);
        Assert.Equal(2, list.Count);
    }

    [Fact]
    public async Task GetPublisherByGameKey_NotFound_ReturnsNotFound()
    {
        _mockEngine.Setup(e => e.GetPublisherByGameKeyAsync("missing"))
                   .ReturnsAsync((PublisherDto?)null);

        var result = await _controller.GetPublisherByGameKey("missing");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetGamesByPublisherName_EmptyList_ReturnsNotFound()
    {
        _mockEngine.Setup(e => e.GetGamesByPublisherNameAsync("Empty"))
                   .ReturnsAsync([]);

        var result = await _controller.GetGamesByPublisherName("Empty");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdatePublisher_InvalidModel_ReturnsBadRequest()
    {
        // Arrange
        var controller = new PublishersController(_mockEngine.Object);
        controller.ModelState.AddModelError("CompanyName", "Required");

        var request = new UpdatePublisherRequest
        {
            Publisher = new PublisherPayload
            {
                Id = Guid.NewGuid(),
                CompanyName = " ", // invalid
                HomePage = " ",
                Description = " ",
            },
        };

        // Act
        var result = await controller.UpdatePublisher(request);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreatePlatform_InvalidModel_ReturnsBadRequest()
    {
        // Arrange
        var mockPlatformEngine = new Mock<IPlatformEngine>();
        var mockGameEngine = new Mock<IGameEngine>();

        var controller = new PlatformsController(mockPlatformEngine.Object, mockGameEngine.Object);

        controller.ModelState.AddModelError("Type", "Required");

        var request = new CreatePlatformRequest
        {
            Platform = new CreatePlatformDto { Type = " " },
        };

        // Act
        var result = await controller.CreatePlatform(request);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
    }
}
