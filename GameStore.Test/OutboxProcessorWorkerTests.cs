using System;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GameStore.Engine.Engine.Outbox;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using GameStore.Repository.Mongo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GameStore.Test;

public class OutboxProcessorWorkerTests
{
    [Fact]
    public async Task ProcessMessageAsyncWhenProjectionFailsShouldMarkMessageAsFailed()
    {
        var worker = CreateWorker();

        var outboxRepository = new Mock<IOutboxRepository>();
        var mongoContext = CreateMongoContext();
        var jsonOptions = new JsonSerializerOptions();

        var message = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = "UnknownEventType",
            Payload = "{}",
            RetryCount = 0,
            Status = OutboxStatuses.Pending,
        };

        outboxRepository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await InvokeInstanceAsync(
            worker,
            "ProcessMessageAsync",
            message,
            outboxRepository.Object,
            mongoContext.Object,
            jsonOptions,
            CancellationToken.None);

        Assert.Equal(OutboxStatuses.Failed, message.Status);
        Assert.Equal(1, message.RetryCount);
        Assert.False(string.IsNullOrWhiteSpace(message.Error));

        outboxRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task ProcessMessageAsyncWhenRetryCountReachesMaxShouldMarkMessageAsDeadLetter()
    {
        var worker = CreateWorker();

        var outboxRepository = new Mock<IOutboxRepository>();
        var mongoContext = CreateMongoContext();
        var jsonOptions = new JsonSerializerOptions();

        var message = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = "UnknownEventType",
            Payload = "{}",
            RetryCount = 4,
            Status = OutboxStatuses.Pending,
        };

        outboxRepository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await InvokeInstanceAsync(
            worker,
            "ProcessMessageAsync",
            message,
            outboxRepository.Object,
            mongoContext.Object,
            jsonOptions,
            CancellationToken.None);

        Assert.Equal(OutboxStatuses.DeadLetter, message.Status);
        Assert.Equal(5, message.RetryCount);
        Assert.False(string.IsNullOrWhiteSpace(message.Error));

        outboxRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task MarkProcessingAsyncShouldSetStatusToProcessingAndClearError()
    {
        var outboxRepository = new Mock<IOutboxRepository>();

        outboxRepository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var message = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = OutboxEventTypes.GameCreated,
            Payload = "{}",
            Status = OutboxStatuses.Pending,
            Error = "old error",
        };

        await InvokeStaticAsync(
            typeof(OutboxProcessorWorker),
            "MarkProcessingAsync",
            message,
            outboxRepository.Object,
            CancellationToken.None);

        Assert.Equal(OutboxStatuses.Processing, message.Status);
        Assert.Null(message.Error);

        outboxRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MarkProcessedAsyncShouldSetStatusToProcessedAndSetProcessedAtUtc()
    {
        var outboxRepository = new Mock<IOutboxRepository>();

        outboxRepository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var message = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = OutboxEventTypes.GameCreated,
            Payload = "{}",
            Status = OutboxStatuses.Processing,
            Error = "should be cleared",
        };

        await InvokeStaticAsync(
            typeof(OutboxProcessorWorker),
            "MarkProcessedAsync",
            message,
            outboxRepository.Object,
            CancellationToken.None);

        Assert.Equal(OutboxStatuses.Processed, message.Status);
        Assert.NotNull(message.ProcessedAtUtc);
        Assert.Null(message.Error);

        outboxRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(5L, 5L, true)]
    [InlineData(6L, 5L, true)]
    [InlineData(4L, 5L, false)]
    public void IsStaleOrDuplicateShouldReturnExpectedValue(
        long currentVersion,
        long incomingVersion,
        bool expected)
    {
        var result = InvokeStaticResult<bool>(
            typeof(OutboxProcessorWorker),
            "IsStaleOrDuplicate",
            currentVersion,
            incomingVersion);

        Assert.Equal(expected, result);
    }

    private static OutboxProcessorWorker CreateWorker()
    {
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var logger = new Mock<ILogger<OutboxProcessorWorker>>();

        return new OutboxProcessorWorker(
            scopeFactory.Object,
            logger.Object);
    }

    private static Mock<IMongoReadDbContext> CreateMongoContext()
    {
        return new Mock<IMongoReadDbContext>();
    }

    private static async Task InvokeInstanceAsync(
        object instance,
        string methodName,
        params object[] parameters)
    {
        var method = instance.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException($"Method '{methodName}' was not found.");
        var result = method.Invoke(instance, parameters);

        if (result is Task task)
        {
            await task;
        }
    }

    private static async Task InvokeStaticAsync(
        Type type,
        string methodName,
        params object[] parameters)
    {
        var method = type.GetMethod(
            methodName,
            BindingFlags.Static | BindingFlags.NonPublic) ?? throw new InvalidOperationException($"Method '{methodName}' was not found.");
        var result = method.Invoke(null, parameters);

        if (result is Task task)
        {
            await task;
        }
    }

    private static TResult InvokeStaticResult<TResult>(
        Type type,
        string methodName,
        params object[] parameters)
    {
        var method = type.GetMethod(
            methodName,
            BindingFlags.Static | BindingFlags.NonPublic) ?? throw new InvalidOperationException($"Method '{methodName}' was not found.");
        var result = method.Invoke(null, parameters);

        return result is TResult typedResult
            ? typedResult
            : throw new InvalidOperationException(
            $"Method '{methodName}' did not return {typeof(TResult).Name}.");
    }
}