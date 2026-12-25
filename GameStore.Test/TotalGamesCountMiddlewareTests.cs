using GameStore.Engine.Interfaces;
using GameStore.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace GameStore.Test;

public class TotalGamesCountMiddlewareTests
{
    [Fact]
    public async Task InvokeAsyncSetsHeaderWithTotalGamesCount()
    {
        // Arrange
        var engineMock = new Mock<IGameEngine>();
        engineMock
            .Setup(e => e.GetTotalGamesCountAsync())
            .ReturnsAsync(4);

        var cache = new MemoryCache(new MemoryCacheOptions());

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        RequestDelegate next = _ => Task.CompletedTask;

        var middleware = new TotalGamesCountMiddleware(next, cache);

        // Act
        await middleware.InvokeAsync(context, engineMock.Object);

        // Assert
        Assert.True(context.Response.Headers.ContainsKey("x-total-numbers-of-games"));
        Assert.Equal("4", context.Response.Headers["x-total-numbers-of-games"].ToString());
    }

    [Fact]
    public async Task InvokeAsyncUsesCacheForMultipleRequests()
    {
        // Arrange
        var engineMock = new Mock<IGameEngine>();
        engineMock
            .Setup(e => e.GetTotalGamesCountAsync())
            .ReturnsAsync(4);

        var cache = new MemoryCache(new MemoryCacheOptions());

        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = new TotalGamesCountMiddleware(next, cache);

        var ctx1 = new DefaultHttpContext();
        ctx1.Response.Body = new MemoryStream();

        var ctx2 = new DefaultHttpContext();
        ctx2.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(ctx1, engineMock.Object);
        await middleware.InvokeAsync(ctx2, engineMock.Object);

        // Assert
        engineMock.Verify(e => e.GetTotalGamesCountAsync(), Times.Once);
    }
}
