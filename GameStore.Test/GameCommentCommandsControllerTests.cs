using System.Security.Claims;
using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class GameCommentCommandsControllerTests
{
    [Fact]
    public async Task AddCommentAsync_WhenModelStateIsInvalid_ShouldReturnBadRequest()
    {
        var engine = new Mock<ICommentEngine>();
        var controller = new GameCommentCommandsController(engine.Object);
        controller.ModelState.AddModelError("Comment", "Required");

        var request = new AddCommentRequest
        {
            Comment = new CommentContentRequest
            {
                Name = "Bob",
                Body = "Hello",
            },
            ParentId = null,
            Action = "Reply",
        };

        var result = await controller.AddCommentAsync("halo", request);

        Assert.IsType<BadRequestObjectResult>(result);

        engine.Verify(
            x => x.AddCommentAsync(
                It.IsAny<string>(),
                It.IsAny<AddCommentDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AddCommentAsync_WhenParentIdIsInvalid_ShouldReturnBadRequest()
    {
        var engine = new Mock<ICommentEngine>();
        var controller = new GameCommentCommandsController(engine.Object);

        var request = new AddCommentRequest
        {
            Comment = new CommentContentRequest
            {
                Name = "Bob",
                Body = "Hello",
            },
            ParentId = "not-a-guid",
            Action = "Reply",
        };

        var result = await controller.AddCommentAsync("halo", request);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("ParentId must be a valid GUID.", badRequest.Value);

        engine.Verify(
            x => x.AddCommentAsync(
                It.IsAny<string>(),
                It.IsAny<AddCommentDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AddCommentAsync_WhenParentIdIsMissing_ShouldCallEngineWithNullParentId()
    {
        var engine = new Mock<ICommentEngine>();
        var cancellationToken = new CancellationTokenSource().Token;

        var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, "test-user-id"),
        new(ClaimTypes.Name, "Bob"),
    };

        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var user = new ClaimsPrincipal(identity);

        var controller = new GameCommentCommandsController(engine.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = user,
                },
            },
        };

        var request = new AddCommentRequest
        {
            Comment = new CommentContentRequest
            {
                Name = "Bob",
                Body = "Hello",
            },
            ParentId = null,
            Action = "Reply",
        };

        var result = await controller.AddCommentAsync("halo", request, cancellationToken);

        Assert.IsType<OkResult>(result);

        engine.Verify(
            x => x.AddCommentAsync(
                "halo",
                It.Is<AddCommentDto>(dto =>
                    dto.Name == "Bob" &&
                    dto.Body == "Hello" &&
                    dto.ParentId == null &&
                    dto.Action == "Reply"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AddCommentAsync_WhenParentIdIsValid_ShouldParseAndCallEngine()
    {
        var engine = new Mock<ICommentEngine>();
        var cancellationToken = new CancellationTokenSource().Token;
        var parentId = Guid.NewGuid();

        var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, "test-user-id"),
        new(ClaimTypes.Name, "Bob"),
    };

        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var user = new ClaimsPrincipal(identity);

        var controller = new GameCommentCommandsController(engine.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = user,
                },
            },
        };

        var request = new AddCommentRequest
        {
            Comment = new CommentContentRequest
            {
                Name = "Bob",
                Body = "Hello",
            },
            ParentId = parentId.ToString(),
            Action = "Reply",
        };

        var result = await controller.AddCommentAsync("halo", request, cancellationToken);

        Assert.IsType<OkResult>(result);

        engine.Verify(
            x => x.AddCommentAsync(
                "halo",
                It.Is<AddCommentDto>(dto =>
                    dto.Name == "Bob" &&
                    dto.Body == "Hello" &&
                    dto.ParentId == parentId &&
                    dto.Action == "Reply"),
                cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task DeleteCommentAsync_ShouldCallEngineAndReturnOk()
    {
        var engine = new Mock<ICommentEngine>();
        var controller = new GameCommentCommandsController(engine.Object);
        var commentId = Guid.NewGuid();

        var result = await controller.DeleteCommentAsync("halo", commentId);

        Assert.IsType<OkResult>(result);

        engine.Verify(
            x => x.DeleteCommentAsync("halo", commentId),
            Times.Once);
    }

    [Fact]
    public async Task UpdateCommentAsync_WhenModelStateIsInvalid_ShouldReturnBadRequest()
    {
        var engine = new Mock<ICommentEngine>();
        var controller = new GameCommentCommandsController(engine.Object);
        controller.ModelState.AddModelError("Body", "Required");

        var request = new UpdateCommentRequest
        {
            Body = "Updated",
        };

        var result = await controller.UpdateCommentAsync("halo", Guid.NewGuid(), request);

        Assert.IsType<BadRequestObjectResult>(result);

        engine.Verify(
            x => x.UpdateCommentAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateCommentAsync_WhenModelStateIsValid_ShouldCallEngineAndReturnOk()
    {
        var engine = new Mock<ICommentEngine>();
        var controller = new GameCommentCommandsController(engine.Object);
        var commentId = Guid.NewGuid();

        var request = new UpdateCommentRequest
        {
            Body = "Updated",
        };

        var result = await controller.UpdateCommentAsync("halo", commentId, request);

        Assert.IsType<OkResult>(result);

        engine.Verify(
            x => x.UpdateCommentAsync("halo", commentId, "Updated"),
            Times.Once);
    }
}