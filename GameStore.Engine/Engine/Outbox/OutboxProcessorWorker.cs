using System.Text.Json;
using GameStore.Engine.DTO;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace GameStore.Engine.Engine.Outbox;

public sealed class OutboxProcessorWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessorWorker> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private const int MaxRetries = 5;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<OutboxProcessorWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox processor started.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await ProcessCycleSafelyAsync(stoppingToken);
            }
        }
        finally
        {
            _logger.LogInformation("Outbox processor stopped.");
        }
    }

    private async Task ProcessCycleSafelyAsync(CancellationToken stoppingToken)
    {
        try
        {
            var processedAny = await ProcessCycleAsync(stoppingToken);

            if (!processedAny)
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Unhandled error in outbox processor.");
            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task<bool> ProcessCycleAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var options = scope.ServiceProvider
            .GetRequiredService<IOptions<MongoReadModelOptions>>()
            .Value;

        if (!options.Enabled)
        {
            return false;
        }

        var outboxRepository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var mongoContext = scope.ServiceProvider.GetRequiredService<IMongoReadDbContext>();
        var jsonOptions = scope.ServiceProvider.GetRequiredService<JsonSerializerOptions>();

        var messages = await outboxRepository.GetPendingBatchAsync(BatchSize, stoppingToken);

        if (messages.Count == 0)
        {
            return false;
        }

        foreach (var message in messages)
        {
            if (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            await ProcessMessageAsync(
                message,
                outboxRepository,
                mongoContext,
                jsonOptions,
                stoppingToken);
        }

        return true;
    }

    private async Task ProcessMessageAsync(
        OutboxMessage message,
        IOutboxRepository outboxRepository,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken stoppingToken)
    {
        try
        {
            await MarkProcessingAsync(message, outboxRepository, stoppingToken);
            await ProjectToMongoAsync(message, mongoContext, jsonOptions, stoppingToken);
            await MarkProcessedAsync(message, outboxRepository, stoppingToken);
        }
        catch (Exception ex)
        {
            await MarkFailedAsync(message, outboxRepository, ex, stoppingToken);
        }
    }

    private static async Task MarkProcessingAsync(
        OutboxMessage message,
        IOutboxRepository outboxRepository,
        CancellationToken cancellationToken)
    {
        message.Status = OutboxStatuses.Processing;
        message.Error = null;
        await outboxRepository.SaveChangesAsync(cancellationToken);
    }

    private static async Task MarkProcessedAsync(
        OutboxMessage message,
        IOutboxRepository outboxRepository,
        CancellationToken cancellationToken)
    {
        message.Status = OutboxStatuses.Processed;
        message.ProcessedAtUtc = DateTime.UtcNow;
        message.Error = null;
        await outboxRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task MarkFailedAsync(
        OutboxMessage message,
        IOutboxRepository outboxRepository,
        Exception ex,
        CancellationToken cancellationToken)
    {
        message.RetryCount++;
        message.Error = ex.Message;
        message.Status = message.RetryCount >= MaxRetries
            ? OutboxStatuses.DeadLetter
            : OutboxStatuses.Failed;

        await outboxRepository.SaveChangesAsync(cancellationToken);

        _logger.LogError(
            ex,
            "Failed to process outbox message {MessageId} of type {EventType}. RetryCount={RetryCount}",
            message.Id,
            message.EventType,
            message.RetryCount);
    }

    private static async Task ProjectToMongoAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        switch (message.EventType)
        {
            case OutboxEventTypes.GameCreated:
                await HandleGameCreatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GameUpdated:
                await HandleGameUpdatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GameDeleted:
                await HandleGameDeletedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GameViewed:
                await HandleGameViewedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.CommentAdded:
                await HandleCommentAddedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.CommentUpdated:
                await HandleCommentUpdatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.CommentDeleted:
                await HandleCommentDeletedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.PublisherCreated:
                await HandlePublisherCreatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.PublisherUpdated:
                await HandlePublisherUpdatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.PublisherDeleted:
                await HandlePublisherDeletedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GenreCreated:
                await HandleGenreCreatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GenreUpdated:
                await HandleGenreUpdatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GenreDeleted:
                await HandleGenreDeletedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.PlatformCreated:
                await HandlePlatformCreatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.PlatformUpdated:
                await HandlePlatformUpdatedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.PlatformDeleted:
                await HandlePlatformDeletedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GameGenresChanged:
                await HandleGameGenresChangedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            case OutboxEventTypes.GamePlatformsChanged:
                await HandleGamePlatformsChangedAsync(message, mongoContext, jsonOptions, cancellationToken);
                break;
            default:
                throw new InvalidOperationException($"Unknown event type '{message.EventType}'.");
        }
    }

    private static bool IsStaleOrDuplicate(long currentVersion, long incomingVersion)
        => currentVersion >= incomingVersion;

    private static bool IsOlder(long currentVersion, long incomingVersion)
    => currentVersion > incomingVersion;

    private static async Task HandleGameCreatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GameCreatedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GameCreatedEvent payload.");

        var existing = await mongoContext.Games
            .Find(x => x.GameId == payload.GameId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null && IsStaleOrDuplicate(existing.Version, payload.Version))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var document = new GameReadDocument
        {
            Id = payload.GameId,
            GameId = payload.GameId,
            Key = payload.Key,
            Name = payload.Name,
            NormalizedName = payload.Name.Trim().ToLowerInvariant(),
            Description = payload.Description,
            Price = payload.Price,
            Discount = payload.Discount,
            UnitInStock = payload.UnitInStock,
            Publisher = existing?.Publisher ?? new PublisherReadDocument(),
            Genres = existing?.Genres ?? [],
            Platforms = existing?.Platforms ?? [],
            ViewsCount = existing?.ViewsCount ?? 0,
            CommentsCount = existing?.CommentsCount ?? 0,
            CreatedAt = payload.CreatedAtUtc,
            UpdatedAt = payload.CreatedAtUtc,
            LastSyncedAt = now,
            Version = payload.Version,
        };

        await mongoContext.Games.ReplaceOneAsync(
            x => x.GameId == payload.GameId,
            document,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }

    private static async Task HandleGameUpdatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GameUpdatedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GameUpdatedEvent payload.");

        var existing = await mongoContext.Games
            .Find(x => x.GameId == payload.GameId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            var now = DateTime.UtcNow;

            var document = new GameReadDocument
            {
                Id = payload.GameId,
                GameId = payload.GameId,
                Key = payload.Key,
                Name = payload.Name,
                NormalizedName = payload.Name.Trim().ToLowerInvariant(),
                Description = payload.Description,
                Price = payload.Price,
                Discount = payload.Discount,
                UnitInStock = payload.UnitInStock,
                Publisher = new PublisherReadDocument(),
                Genres = [],
                Platforms = [],
                ViewsCount = 0,
                CommentsCount = 0,
                CreatedAt = payload.UpdatedAtUtc,
                UpdatedAt = payload.UpdatedAtUtc,
                LastSyncedAt = now,
                Version = payload.Version,
            };

            await mongoContext.Games.ReplaceOneAsync(
                x => x.GameId == payload.GameId,
                document,
                new ReplaceOptions { IsUpsert = true },
                cancellationToken);

            return;
        }

        if (IsStaleOrDuplicate(existing.Version, payload.Version))
        {
            return;
        }

        var update = Builders<GameReadDocument>.Update
            .Set(x => x.Key, payload.Key)
            .Set(x => x.Name, payload.Name)
            .Set(x => x.NormalizedName, payload.Name.Trim().ToLowerInvariant())
            .Set(x => x.Description, payload.Description)
            .Set(x => x.Price, payload.Price)
            .Set(x => x.Discount, payload.Discount)
            .Set(x => x.UnitInStock, payload.UnitInStock)
            .Set(x => x.UpdatedAt, payload.UpdatedAtUtc)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow)
            .Set(x => x.Version, payload.Version);

        await mongoContext.Games.UpdateOneAsync(
            x => x.GameId == payload.GameId,
            update,
            cancellationToken: cancellationToken);
    }

    private static async Task HandleGameDeletedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GameDeletedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GameDeletedEvent payload.");

        await mongoContext.Comments.DeleteManyAsync(
            x => x.GameId == payload.GameId,
            cancellationToken);

        await mongoContext.Games.DeleteOneAsync(
            x => x.GameId == payload.GameId,
            cancellationToken);
    }

    private static async Task HandleGameViewedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GameViewedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GameViewedEvent payload.");

        var update = Builders<GameReadDocument>.Update
            .Set(x => x.ViewsCount, payload.ViewsCount)
            .Set(x => x.UpdatedAt, payload.ViewedAtUtc)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow)
            .Set(x => x.Version, payload.Version);

        await mongoContext.Games.UpdateOneAsync(
            x => x.GameId == payload.GameId && x.Version < payload.Version,
            update,
            cancellationToken: cancellationToken);
    }

    private static async Task HandleCommentAddedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<CommentAddedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize CommentAddedEvent payload.");

        var existing = await mongoContext.Comments
            .Find(x => x.CommentId == payload.CommentId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null && IsStaleOrDuplicate(existing.Version, payload.Version))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var commentDocument = new GameCommentReadDocument
        {
            Id = payload.CommentId,
            CommentId = payload.CommentId,
            GameId = payload.GameId,
            GameKey = payload.GameKey,
            ParentCommentId = payload.ParentCommentId,
            QuotedCommentId = payload.QuotedCommentId,
            Name = payload.Name,
            Body = payload.Body,
            Action = payload.Action,
            IsDeleted = payload.IsDeleted,
            CreatedAtUtc = payload.CreatedAtUtc,
            UpdatedAtUtc = payload.CreatedAtUtc,
            Version = payload.Version,
        };

        await mongoContext.Comments.ReplaceOneAsync(
            x => x.CommentId == payload.CommentId,
            commentDocument,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

        await RefreshCommentsCountAsync(payload.GameId, mongoContext, now, cancellationToken);
    }

    private static async Task HandleCommentUpdatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<CommentUpdatedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize CommentUpdatedEvent payload.");

        var existing = await mongoContext.Comments
            .Find(x => x.CommentId == payload.CommentId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            var document = new GameCommentReadDocument
            {
                Id = payload.CommentId,
                CommentId = payload.CommentId,
                GameId = payload.GameId,
                GameKey = payload.GameKey,
                ParentCommentId = payload.ParentCommentId,
                QuotedCommentId = payload.QuotedCommentId,
                Name = payload.Name,
                Body = payload.Body,
                Action = payload.Action,
                IsDeleted = payload.IsDeleted,
                CreatedAtUtc = payload.UpdatedAtUtc,
                UpdatedAtUtc = payload.UpdatedAtUtc,
                Version = payload.Version,
            };

            await mongoContext.Comments.ReplaceOneAsync(
                x => x.CommentId == payload.CommentId,
                document,
                new ReplaceOptions { IsUpsert = true },
                cancellationToken);

            await RefreshCommentsCountAsync(payload.GameId, mongoContext, DateTime.UtcNow, cancellationToken);
            return;
        }

        if (IsStaleOrDuplicate(existing.Version, payload.Version))
        {
            return;
        }

        var update = Builders<GameCommentReadDocument>.Update
            .Set(x => x.GameId, payload.GameId)
            .Set(x => x.GameKey, payload.GameKey)
            .Set(x => x.ParentCommentId, payload.ParentCommentId)
            .Set(x => x.QuotedCommentId, payload.QuotedCommentId)
            .Set(x => x.Name, payload.Name)
            .Set(x => x.Body, payload.Body)
            .Set(x => x.Action, payload.Action)
            .Set(x => x.IsDeleted, payload.IsDeleted)
            .Set(x => x.UpdatedAtUtc, payload.UpdatedAtUtc)
            .Set(x => x.Version, payload.Version);

        await mongoContext.Comments.UpdateOneAsync(
            x => x.CommentId == payload.CommentId,
            update,
            cancellationToken: cancellationToken);

        await RefreshCommentsCountAsync(payload.GameId, mongoContext, DateTime.UtcNow, cancellationToken);
    }

    private static async Task HandleCommentDeletedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<CommentDeletedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize CommentDeletedEvent payload.");

        var existing = await mongoContext.Comments
            .Find(x => x.CommentId == payload.CommentId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            return;
        }

        if (IsStaleOrDuplicate(existing.Version, payload.Version))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var update = Builders<GameCommentReadDocument>.Update
            .Set(x => x.IsDeleted, true)
            .Set(x => x.UpdatedAtUtc, payload.DeletedAtUtc)
            .Set(x => x.Version, payload.Version);

        await mongoContext.Comments.UpdateOneAsync(
            x => x.CommentId == payload.CommentId,
            update,
            cancellationToken: cancellationToken);

        await RefreshCommentsCountAsync(payload.GameId, mongoContext, now, cancellationToken);
    }

    private static async Task HandlePublisherCreatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<PublisherCreatedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize PublisherCreatedEvent payload.");

        var publisherDoc = new PublisherReadDocument
        {
            Id = payload.PublisherId,
            CompanyName = payload.CompanyName,
        };

        var update = Builders<GameReadDocument>.Update
            .Set(x => x.Publisher, publisherDoc)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow);

        await mongoContext.Games.UpdateManyAsync(
            x => x.Publisher.Id == payload.PublisherId,
            update,
            cancellationToken: cancellationToken);
    }

    private static async Task HandlePublisherUpdatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<PublisherUpdatedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize PublisherUpdatedEvent payload.");

        var publisherDoc = new PublisherReadDocument
        {
            Id = payload.PublisherId,
            CompanyName = payload.CompanyName,
        };

        var update = Builders<GameReadDocument>.Update
            .Set(x => x.Publisher, publisherDoc)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow);

        await mongoContext.Games.UpdateManyAsync(
            x => x.Publisher.Id == payload.PublisherId,
            update,
            cancellationToken: cancellationToken);
    }

    private static async Task HandlePublisherDeletedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<PublisherDeletedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize PublisherDeletedEvent payload.");

        var update = Builders<GameReadDocument>.Update
            .Set(x => x.Publisher, new PublisherReadDocument())
            .Set(x => x.LastSyncedAt, DateTime.UtcNow);

        await mongoContext.Games.UpdateManyAsync(
            x => x.Publisher.Id == payload.PublisherId,
            update,
            cancellationToken: cancellationToken);
    }

    private static Task HandleGenreCreatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        _ = message;
        _ = mongoContext;
        _ = jsonOptions;
        _ = cancellationToken;
        return Task.CompletedTask;
    }

    private static async Task HandleGenreUpdatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GenreUpdatedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GenreUpdatedEvent payload.");

        var games = await mongoContext.Games
            .Find(x => x.Genres.Any(g => g.Id == payload.GenreId))
            .ToListAsync(cancellationToken);

        foreach (var game in games)
        {
            var changed = false;

            foreach (var genre in game.Genres.Where(g => g.Id == payload.GenreId))
            {
                genre.Name = payload.Name;
                changed = true;
            }

            if (!changed)
            {
                continue;
            }

            game.LastSyncedAt = DateTime.UtcNow;

            await mongoContext.Games.ReplaceOneAsync(
                x => x.GameId == game.GameId,
                game,
                new ReplaceOptions { IsUpsert = false },
                cancellationToken);
        }
    }

    private static async Task HandleGenreDeletedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GenreDeletedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GenreDeletedEvent payload.");

        var update = Builders<GameReadDocument>.Update
            .PullFilter(x => x.Genres, g => g.Id == payload.GenreId)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow);

        await mongoContext.Games.UpdateManyAsync(
            x => x.Genres.Any(g => g.Id == payload.GenreId),
            update,
            cancellationToken: cancellationToken);
    }

    private static Task HandlePlatformCreatedAsync(
    OutboxMessage message,
    IMongoReadDbContext mongoContext,
    JsonSerializerOptions jsonOptions,
    CancellationToken cancellationToken)
    {
        _ = message;
        _ = mongoContext;
        _ = jsonOptions;
        _ = cancellationToken;
        return Task.CompletedTask;
    }

    private static async Task HandlePlatformUpdatedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<PlatformUpdatedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize PlatformUpdatedEvent payload.");

        var games = await mongoContext.Games
            .Find(x => x.Platforms.Any(p => p.Id == payload.PlatformId))
            .ToListAsync(cancellationToken);

        foreach (var game in games)
        {
            var changed = false;

            foreach (var platform in game.Platforms.Where(p => p.Id == payload.PlatformId))
            {
                platform.Type = payload.Type;
                changed = true;
            }

            if (!changed)
            {
                continue;
            }

            game.LastSyncedAt = DateTime.UtcNow;

            await mongoContext.Games.ReplaceOneAsync(
                x => x.GameId == game.GameId,
                game,
                new ReplaceOptions { IsUpsert = false },
                cancellationToken);
        }
    }

    private static async Task HandlePlatformDeletedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<PlatformDeletedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize PlatformDeletedEvent payload.");

        var update = Builders<GameReadDocument>.Update
            .PullFilter(x => x.Platforms, p => p.Id == payload.PlatformId)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow);

        await mongoContext.Games.UpdateManyAsync(
            x => x.Platforms.Any(p => p.Id == payload.PlatformId),
            update,
            cancellationToken: cancellationToken);
    }

    private static async Task HandleGameGenresChangedAsync(
    OutboxMessage message,
    IMongoReadDbContext mongoContext,
    JsonSerializerOptions jsonOptions,
    CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GameGenresChangedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GameGenresChangedEvent payload.");

        var existing = await mongoContext.Games
            .Find(x => x.GameId == payload.GameId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null || IsOlder(existing.Version, payload.Version))
        {
            return;
        }

        var genres = payload.Genres
            .Select(x => new GenreReadDocument
            {
                Id = x.Id,
                Name = x.Name,
            })
            .ToList();

        var update = Builders<GameReadDocument>.Update
            .Set(x => x.Genres, genres)
            .Set(x => x.UpdatedAt, payload.ChangedAtUtc)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow)
            .Set(x => x.Version, payload.Version);

        await mongoContext.Games.UpdateOneAsync(
            x => x.GameId == payload.GameId,
            update,
            cancellationToken: cancellationToken);
    }

    private static async Task HandleGamePlatformsChangedAsync(
        OutboxMessage message,
        IMongoReadDbContext mongoContext,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<GamePlatformsChangedEvent>(message.Payload, jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize GamePlatformsChangedEvent payload.");

        var existing = await mongoContext.Games
            .Find(x => x.GameId == payload.GameId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null || IsOlder(existing.Version, payload.Version))
        {
            return;
        }

        var platforms = payload.Platforms
            .Select(x => new PlatformReadDocument
            {
                Id = x.Id,
                Type = x.Type,
            })
            .ToList();

        var update = Builders<GameReadDocument>.Update
            .Set(x => x.Platforms, platforms)
            .Set(x => x.UpdatedAt, payload.ChangedAtUtc)
            .Set(x => x.LastSyncedAt, DateTime.UtcNow)
            .Set(x => x.Version, payload.Version);

        await mongoContext.Games.UpdateOneAsync(
            x => x.GameId == payload.GameId,
            update,
            cancellationToken: cancellationToken);
    }

    private static async Task RefreshCommentsCountAsync(
        Guid gameId,
        IMongoReadDbContext mongoContext,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var commentsCount = await mongoContext.Comments
            .CountDocumentsAsync(
                x => x.GameId == gameId && !x.IsDeleted,
                cancellationToken: cancellationToken);

        var gameUpdate = Builders<GameReadDocument>.Update
            .Set(x => x.CommentsCount, (int)commentsCount)
            .Set(x => x.UpdatedAt, now)
            .Set(x => x.LastSyncedAt, now);

        await mongoContext.Games.UpdateOneAsync(
            x => x.GameId == gameId,
            gameUpdate,
            cancellationToken: cancellationToken);
    }
}