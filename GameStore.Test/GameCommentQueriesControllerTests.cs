using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class GameCommentQueriesControllerTests
{
    [Fact]
    public async Task GetCommentsByGameKeyAsync_ShouldReturnOkWithComments()
    {
        var service = new Mock<ICommentReadService>();
        var cancellationToken = new CancellationTokenSource().Token;
        var comments = new List<CommentDto>
        {
            new(),
            new(),
        };

        service
            .Setup(x => x.GetCommentsByGameKeyAsync("halo", cancellationToken))
            .ReturnsAsync(comments);

        var controller = new GameCommentQueriesController(service.Object);

        var result = await controller.GetCommentsByGameKeyAsync("halo", cancellationToken);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(comments, ok.Value);

        service.Verify(
            x => x.GetCommentsByGameKeyAsync("halo", cancellationToken),
            Times.Once);
    }
}