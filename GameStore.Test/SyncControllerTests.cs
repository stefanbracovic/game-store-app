using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class SyncControllerTests
{
    [Fact]
    public async Task GetHealthAsync_ShouldReturnOkWithDto()
    {
        var service = new Mock<ISyncHealthService>();
        var cancellationToken = new CancellationTokenSource().Token;
        var dto = new SyncHealthDto();

        service
            .Setup(x => x.GetHealthAsync(cancellationToken))
            .ReturnsAsync(dto);

        var controller = new SyncController(service.Object);

        var result = await controller.GetHealthAsync(cancellationToken);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(dto, ok.Value);

        service.Verify(
            x => x.GetHealthAsync(cancellationToken),
            Times.Once);
    }
}