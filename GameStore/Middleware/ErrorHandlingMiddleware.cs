using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using GameStore.Engine.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Middleware;

public sealed class ErrorHandlingMiddleware(
    RequestDelegate next,
    ILogger<ErrorHandlingMiddleware> logger,
    IHostEnvironment env)
{
    private readonly RequestDelegate _next = next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger = logger;
    private readonly IHostEnvironment _env = env;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;

        _logger.LogError(
            exception,
            "Unhandled exception. TraceId: {TraceId}, Path: {Path}",
            traceId,
            context.Request.Path);

        var (statusCode, title) = MapException(exception);

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = _env.IsDevelopment()
                ? exception.Message
                : "An error occurred while processing the request.",
            Instance = context.Request.Path,
        };

        problem.Extensions["traceId"] = traceId;

        if (_env.IsDevelopment())
        {
            problem.Extensions["stackTrace"] = exception.StackTrace;
        }

        if (context.Response.HasStarted)
        {
            _logger.LogWarning(
                "Response already started. Cannot write error response. TraceId: {TraceId}",
                traceId);

            return;
        }

        try
        {
            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(problem, JsonOptions));
        }
        catch (ObjectDisposedException ex)
        {
            _logger.LogError(
                ex,
                "Response stream disposed while writing error response. TraceId: {TraceId}",
                traceId);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(
                ex,
                "Invalid response state while writing error response. TraceId: {TraceId}",
                traceId);
        }
    }

    private static (HttpStatusCode StatusCode, string Title) MapException(Exception exception)
    {
        return exception switch
        {
            NotFoundException => (HttpStatusCode.NotFound, "Resource not found"),
            ValidationDomainException => ((HttpStatusCode)422, "Validation failed"),
            ConflictException => (HttpStatusCode.Conflict, "Conflict"),

            ValidationException => (HttpStatusCode.BadRequest, "Validation failed"),
            ArgumentNullException => (HttpStatusCode.BadRequest, "Missing required value"),
            ArgumentException => (HttpStatusCode.BadRequest, "Invalid request"),

            DbUpdateException => (HttpStatusCode.Conflict, "Database constraint violation"),

            KeyNotFoundException => (HttpStatusCode.NotFound, "Resource not found."),

            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred"),
        };
    }
}