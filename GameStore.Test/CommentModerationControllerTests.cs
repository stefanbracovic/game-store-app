using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class CommentModerationControllerTests
{
    [Fact]
    public async Task GetBanDurationsAsync_ShouldReturnOkWithDurations()
    {
        var engine = new Mock<ICommentEngine>();
        var cancellationToken = new CancellationTokenSource().Token;
        var durations = new List<string> { "1 hour", "1 day", "permanent" };

        engine
            .Setup(x => x.GetBanDurationsAsync(cancellationToken))
            .ReturnsAsync(durations);

        var controller = new CommentModerationController(engine.Object);

        var result = await controller.GetBanDurationsAsync(cancellationToken);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(durations, ok.Value);

        engine.Verify(
            x => x.GetBanDurationsAsync(cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task BanUserAsync_WhenModelStateIsInvalid_ShouldReturnBadRequest()
    {
        var engine = new Mock<ICommentEngine>();
        var controller = new CommentModerationController(engine.Object);
        controller.ModelState.AddModelError("User", "Required");

        var request = new BanUserRequest
        {
            User = "alice",
            Duration = "1 day",
        };

        var result = await controller.BanUserAsync(request);

        Assert.IsType<BadRequestObjectResult>(result);

        engine.Verify(
            x => x.BanUserAsync(It.IsAny<BanUserDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task BanUserAsync_WhenModelStateIsValid_ShouldMapDtoAndReturnOk()
    {
        var engine = new Mock<ICommentEngine>();
        var cancellationToken = new CancellationTokenSource().Token;

        var controller = new CommentModerationController(engine.Object);

        var request = new BanUserRequest
        {
            User = "alice",
            Duration = "1 day",
        };

        var result = await controller.BanUserAsync(request, cancellationToken);

        Assert.IsType<OkResult>(result);

        engine.Verify(
            x => x.BanUserAsync(
                It.Is<BanUserDto>(dto =>
                    dto.User == "alice" &&
                    dto.Duration == "1 day"),
                cancellationToken),
            Times.Once);
    }
}