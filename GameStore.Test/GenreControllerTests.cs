using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Threading.Tasks;
using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using Moq;
using Xunit;

namespace GameStore.Test;

public class GenreControllerTests
{
    [Fact]
    public async Task GetByIdAsync_GenreExists_ReturnsOkWithDto()
    {
        // Arrange
        var genreId = Guid.NewGuid();
        var mockEngine = new Mock<IGenreEngine>();
        mockEngine.Setup(e => e.GetByIdAsync(genreId))
            .ReturnsAsync(new GenreDto { Id = genreId, Name = "RPG" });

        var controller = new GenresController(mockEngine.Object);

        // Act
        var result = await controller.GetByIdAsync(genreId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<GenreDto>(okResult.Value);
        Assert.Equal("RPG", dto.Name);
    }

    [Fact]
    public async Task GetByIdAsync_GenreNotFound_ReturnsNotFound()
    {
        // Arrange
        var mockEngine = new Mock<IGenreEngine>();
        mockEngine.Setup(e => e.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((GenreDto?)null);

        var controller = new GenresController(mockEngine.Object);

        // Act
        var result = await controller.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetAllGenresAsync_HasGenres_ReturnsOkWithDtos()
    {
        // Arrange
        var mockEngine = new Mock<IGenreEngine>();
        mockEngine.Setup(e => e.GetAllGenresAsync())
            .ReturnsAsync([new() { Id = Guid.NewGuid(), Name = "Action" }]);

        var controller = new GenresController(mockEngine.Object);

        // Act
        var result = await controller.GetAllGenresAsync();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dtos = Assert.IsType<List<GenreDto>>(okResult.Value);
        Assert.Single(dtos);
    }

    [Fact]
    public async Task Delete_GenreDeleted_ReturnsNoContent()
    {
        // Arrange
        var genreId = Guid.NewGuid();
        var mockEngine = new Mock<IGenreEngine>();
        mockEngine.Setup(e => e.DeleteAsync(genreId))
            .ReturnsAsync(true);

        var controller = new GenresController(mockEngine.Object);

        // Act
        var result = await controller.Delete(genreId);

        // Assert
        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_GenreNotFound_ReturnsNotFound()
    {
        // Arrange
        var mockEngine = new Mock<IGenreEngine>();
        mockEngine.Setup(e => e.DeleteAsync(It.IsAny<Guid>()))
            .ReturnsAsync(false);

        var controller = new GenresController(mockEngine.Object);

        // Act
        var result = await controller.Delete(Guid.NewGuid());

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdateGenre_ValidRequest_ReturnsOkWithDto()
    {
        // Arrange
        var mockEngine = new Mock<IGenreEngine>();
        mockEngine.Setup(e => e.UpdateGenreAsync(It.IsAny<UpdateGenreDto>()))
            .ReturnsAsync(new GenreDto { Id = Guid.NewGuid(), Name = "Updated Genre" });

        var controller = new GenresController(mockEngine.Object);
        var request = new UpdateGenreRequest
        {
            Genre = new UpdateGenreDto { Id = Guid.NewGuid(), Name = "Updated Genre", ParentGenreId = null },
        };

        // Act
        var result = await controller.UpdateGenre(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<GenreDto>(okResult.Value);
        Assert.Equal("Updated Genre", dto.Name);
    }

    [Fact]
    public async Task GetGenresByParentId_HasGenres_ReturnsOkWithDtos()
    {
        // Arrange
        var parentId = Guid.NewGuid();
        var mockEngine = new Mock<IGenreEngine>();

        mockEngine.Setup(e => e.GetByIdAsync(parentId))
            .ReturnsAsync(new GenreDto { Id = parentId, Name = "Parent" });

        mockEngine.Setup(e => e.GetByParentIdAsync(parentId))
            .ReturnsAsync([new() { Id = Guid.NewGuid(), Name = "Child Genre", ParentGenreId = parentId }]);

        var controller = new GenresController(mockEngine.Object);

        // Act
        var result = await controller.GetSubGenresByParentId(parentId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dtos = Assert.IsType<List<GenreDto>>(okResult.Value);
        Assert.Single(dtos);
        Assert.Equal("Child Genre", dtos[0].Name);
    }

    [Fact]
    public async Task Create_WithEmptyName_ThrowsValidationException()
    {
        // Arrange
        var mockEngine = new Mock<IGenreEngine>();
        var request = new CreateGenreRequest
        {
            Genre = new GenrePayload { Name = "   " },
        };

        mockEngine.Setup(e => e.CreateAsync(It.IsAny<CreateGenreDto>()))
            .ThrowsAsync(new ValidationException("Genre name is required."));

        var controller = new GenresController(mockEngine.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => controller.CreateGenre(request));
    }

    [Fact]
    public async Task UpdateGenre_WithSelfReference_ThrowsValidationException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var mockEngine = new Mock<IGenreEngine>();
        var request = new UpdateGenreRequest
        {
            Genre = new UpdateGenreDto { Id = id, Name = "Adventure", ParentGenreId = id.ToString() },
        };

        mockEngine.Setup(e => e.UpdateGenreAsync(It.IsAny<UpdateGenreDto>()))
            .ThrowsAsync(new ValidationException("Cycled references are not allowed."));

        var controller = new GenresController(mockEngine.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => controller.UpdateGenre(request));
    }

    [Fact]
    public async Task UpdateGenre_WithIndirectCycle_ThrowsValidationException()
    {
        // Arrange
        var aId = Guid.NewGuid();
        var cId = Guid.NewGuid();
        var mockEngine = new Mock<IGenreEngine>();
        var request = new UpdateGenreRequest
        {
            Genre = new UpdateGenreDto { Id = aId, Name = "A", ParentGenreId = cId.ToString() },
        };

        mockEngine.Setup(e => e.UpdateGenreAsync(It.IsAny<UpdateGenreDto>()))
            .ThrowsAsync(new ValidationException("Cycled references are not allowed."));

        var controller = new GenresController(mockEngine.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => controller.UpdateGenre(request));
    }

    [Fact]
    public async Task GetByIdAsync_Found_ReturnsOk()
    {
        var id = Guid.NewGuid();
        var mockEngine = new Mock<IGenreEngine>();
        mockEngine.Setup(e => e.GetByIdAsync(id))
            .ReturnsAsync(new GenreDto { Id = id, Name = "Action" });

        var controller = new GenresController(mockEngine.Object);
        var result = await controller.GetByIdAsync(id);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.IsType<GenreDto>(ok.Value);
    }
}