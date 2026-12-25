using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using System.Text.Json;
using GameStore.Engine.Exceptions;
using GameStore.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GameStore.Test;

public class ErrorHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_KeyNotFoundException_Returns404ProblemJson()
    {
        RequestDelegate next = _ => throw new KeyNotFoundException("missing");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(404, ctx.Response.StatusCode);
        Assert.Equal("application/problem+json", ctx.Response.ContentType);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal(404, jsonDoc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Resource not found.", jsonDoc.RootElement.GetProperty("title").GetString());
        Assert.Equal("An error occurred while processing the request.", jsonDoc.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task InvokeAsync_NotFoundException_Returns404ProblemJson()
    {
        RequestDelegate next = _ => throw new NotFoundException("not found");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(404, ctx.Response.StatusCode);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("Resource not found", jsonDoc.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_ValidationDomainException_Returns422ProblemJson()
    {
        RequestDelegate next = _ => throw new ValidationDomainException("validation failed");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(422, ctx.Response.StatusCode);
        Assert.Equal("application/problem+json", ctx.Response.ContentType);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal(422, jsonDoc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Validation failed", jsonDoc.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_ConflictException_Returns409ProblemJson()
    {
        RequestDelegate next = _ => throw new ConflictException("already exists");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(409, ctx.Response.StatusCode);
        Assert.Equal("application/problem+json", ctx.Response.ContentType);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("Conflict", jsonDoc.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_ValidationException_Returns400ProblemJson()
    {
        RequestDelegate next = _ => throw new ValidationException("bad request");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(400, ctx.Response.StatusCode);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("Validation failed", jsonDoc.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_ArgumentNullException_Returns400ProblemJson()
    {
        RequestDelegate next = _ => throw new ArgumentNullException(nameof(_));
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(400, ctx.Response.StatusCode);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("Missing required value", jsonDoc.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_ArgumentException_Returns400ProblemJson()
    {
        RequestDelegate next = _ => throw new ArgumentException("bad arg");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(400, ctx.Response.StatusCode);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("Invalid request", jsonDoc.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_DbUpdateException_Returns409ProblemJson()
    {
        RequestDelegate next = _ => throw new DbUpdateException("db error");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(409, ctx.Response.StatusCode);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("Database constraint violation", jsonDoc.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task InvokeAsync_UnexpectedException_Returns500ProblemJson()
    {
        RequestDelegate next = _ => throw new Exception("boom");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(500, ctx.Response.StatusCode);
        Assert.Equal("application/problem+json", ctx.Response.ContentType);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal(500, jsonDoc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("An unexpected error occurred", jsonDoc.RootElement.GetProperty("title").GetString());
        Assert.Equal("An error occurred while processing the request.", jsonDoc.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task InvokeAsync_InDevelopment_IncludesExceptionMessageAndStackTrace()
    {
        RequestDelegate next = _ => throw new Exception("boom");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Development");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        Assert.Equal(500, ctx.Response.StatusCode);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("boom", jsonDoc.RootElement.GetProperty("detail").GetString());
        Assert.True(jsonDoc.RootElement.TryGetProperty("stackTrace", out _));
        Assert.True(jsonDoc.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task InvokeAsync_InProduction_DoesNotIncludeStackTrace()
    {
        RequestDelegate next = _ => throw new Exception("boom");
        var logger = new Mock<ILogger<ErrorHandlingMiddleware>>();
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var middleware = new ErrorHandlingMiddleware(next, logger.Object, env.Object);
        var ctx = CreateContext();

        await middleware.InvokeAsync(ctx);

        using var jsonDoc = await ReadBodyAsync(ctx);
        Assert.Equal("An error occurred while processing the request.", jsonDoc.RootElement.GetProperty("detail").GetString());
        Assert.False(jsonDoc.RootElement.TryGetProperty("stackTrace", out _));
        Assert.True(jsonDoc.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task InvokeAsync_ShouldLogRequestAndResponse_AndCopyResponseToOriginalStream()
    {
        var logger = new Mock<ILogger<RequestLoggingMiddleware>>();

        RequestDelegate next = async context =>
        {
            context.Response.StatusCode = StatusCodes.Status201Created;
            await context.Response.WriteAsync("pong");
        };

        var middleware = new RequestLoggingMiddleware(next, logger.Object);

        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/test";
        context.Connection.RemoteIpAddress = IPAddress.Loopback;

        var requestStream = new MemoryStream(Encoding.UTF8.GetBytes("ping"));
        context.Request.Body = requestStream;

        var originalResponseStream = new MemoryStream();
        context.Response.Body = originalResponseStream;

        await middleware.InvokeAsync(context);

        Assert.Same(originalResponseStream, context.Response.Body);

        originalResponseStream.Position = 0;
        using var reader = new StreamReader(originalResponseStream, Encoding.UTF8);
        var responseText = await reader.ReadToEndAsync();

        Assert.Equal("pong", responseText);

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) =>
                    v.ToString()!.Contains("Request from") &&
                    v.ToString()!.Contains("/api/test") &&
                    v.ToString()!.Contains("201") &&
                    v.ToString()!.Contains("ping") &&
                    v.ToString()!.Contains("pong")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WhenNextThrows_ShouldRestoreOriginalResponseBodyAndRethrow()
    {
        var logger = new Mock<ILogger<RequestLoggingMiddleware>>();

        RequestDelegate next = _ => throw new InvalidOperationException("boom");

        var middleware = new RequestLoggingMiddleware(next, logger.Object);

        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/test";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("ping"));

        var originalResponseStream = new MemoryStream();
        context.Response.Body = originalResponseStream;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => middleware.InvokeAsync(context));

        Assert.Equal("boom", exception.Message);
        Assert.Same(originalResponseStream, context.Response.Body);

        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    private static DefaultHttpContext CreateContext()
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        return ctx;
    }

    private static async Task<JsonDocument> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return JsonDocument.Parse(body);
    }
}
