using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace GameStore.Test;

public class MongoReadModelBackfillService(
    GameStoreDbContext dbContext,
    IMongoReadDbContext mongoReadDbContext) : IMongoReadModelBackfillService
{
    private const int BatchSize = 5_000;

    private readonly GameStoreDbContext _dbContext = dbContext;
    private readonly IMongoReadDbContext _mongoReadDbContext = mongoReadDbContext;

    public async Task RunInitialSyncAsync(CancellationToken cancellationToken = default)
    {
        if (_dbContext.Database.IsRelational())
        {
            _dbContext.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        }

        await BackfillGamesAsync(cancellationToken);
        await BackfillCommentsAsync(cancellationToken);
    }

    private static GameReadDocument BuildDocument(
        GameRow g,
        string publisherName,
        IEnumerable<ChildRow> genres,
        IEnumerable<ChildRow> platforms,
        int commentsCount,
        DateTime syncedAt)
    {
        return new GameReadDocument
        {
            Id = g.Id,
            GameId = g.Id,
            Key = g.Key,
            Name = g.Name,
            NormalizedName = g.Name.Trim().ToLowerInvariant(),
            Description = g.Description,
            Price = g.Price,
            Discount = g.Discount,
            UnitInStock = g.UnitInStock,
            Publisher = new PublisherReadDocument { Id = g.PublisherId, CompanyName = publisherName },
            Genres = [.. genres.Select(x => new GenreReadDocument { Id = x.Id, Name = x.Name })],
            Platforms = [.. platforms.Select(x => new PlatformReadDocument { Id = x.Id, Type = x.Name })],
            ViewsCount = g.ViewsCount,
            CommentsCount = commentsCount,
            CreatedAt = g.CreatedAt,
            UpdatedAt = g.CreatedAt,
            LastSyncedAt = syncedAt,
            Version = g.Version,
        };
    }

    private async Task BackfillGamesAsync(CancellationToken ct)
    {
        var sqlCount = await _dbContext.Set<Game>().CountAsync(g => !g.IsDeleted, ct);
        var mongoCount = await _mongoReadDbContext.Games.EstimatedDocumentCountAsync(cancellationToken: ct);
        if (sqlCount == mongoCount)
        {
            return;
        }

        var publishers = await _dbContext.Set<Publisher>()
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.CompanyName, ct);

        Task? pendingWrite = null;
        var skip = 0;

        while (true)
        {
            var games = await _dbContext.Set<Game>()
                .AsNoTracking()
                .Where(g => !g.IsDeleted)
                .OrderBy(g => g.Id)
                .Skip(skip)
                .Take(BatchSize)
                .Select(g => new GameRow(
                    g.Id,
                    g.Key,
                    g.Name,
                    g.Description,
                    g.Price,
                    g.Discount,
                    g.UnitInStock,
                    g.ViewsCount,
                    g.CreatedAt,
                    g.Version,
                    g.PublisherId))
                .ToListAsync(ct);

            if (games.Count == 0)
            {
                break;
            }

            var models = await BuildModelsAsync(games, publishers, ct);

            if (pendingWrite is not null)
            {
                await pendingWrite;
            }

            pendingWrite = _mongoReadDbContext.Games.BulkWriteAsync(
                models, new BulkWriteOptions { IsOrdered = false }, ct);

            skip += BatchSize;
        }

        if (pendingWrite is not null)
        {
            await pendingWrite;
        }
    }

    private async Task<List<ReplaceOneModel<GameReadDocument>>> BuildModelsAsync(
        List<GameRow> games,
        Dictionary<Guid, string> publishers,
        CancellationToken ct)
    {
        var ids = games.Select(g => g.Id).ToList();

        var genres = (await _dbContext.Set<GameGenre>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.GameId))
            .Select(x => new ChildRow(x.GameId, x.GenreId, x.Genre.Name))
            .ToListAsync(ct))
            .ToLookup(x => x.GameId);

        var platforms = (await _dbContext.Set<GamePlatform>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.GameId))
            .Select(x => new ChildRow(x.GameId, x.PlatformId, x.Platform.Type))
            .ToListAsync(ct))
            .ToLookup(x => x.GameId);

        var commentCounts = await _dbContext.Set<Comment>()
            .AsNoTracking()
            .Where(c => ids.Contains(c.GameId) && !c.IsDeleted)
            .GroupBy(c => c.GameId)
            .Select(gr => new { GameId = gr.Key, Count = gr.Count() })
            .ToDictionaryAsync(x => x.GameId, x => x.Count, ct);

        var syncedAt = DateTime.UtcNow;

        return [.. games.Select(g => new ReplaceOneModel<GameReadDocument>(
            Builders<GameReadDocument>.Filter.Eq(x => x.GameId, g.Id),
            BuildDocument(
                g,
                publishers.GetValueOrDefault(g.PublisherId, string.Empty),
                genres[g.Id],
                platforms[g.Id],
                commentCounts.GetValueOrDefault(g.Id),
                syncedAt))
        { IsUpsert = true })];
    }

    private async Task BackfillCommentsAsync(CancellationToken ct)
    {
        var sqlCount = await _dbContext.Set<Comment>().CountAsync(ct);
        var mongoCount = await _mongoReadDbContext.Comments.EstimatedDocumentCountAsync(cancellationToken: ct);
        if (sqlCount == mongoCount)
        {
            return;
        }

        Task? pendingWrite = null;
        var skip = 0;

        while (true)
        {
            var page = await _dbContext.Set<Comment>()
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .Skip(skip)
                .Take(BatchSize)
                .Select(c => new
                {
                    c.Id,
                    c.GameId,
                    GameKey = c.Game.Key,
                    c.ParentCommentId,
                    c.Name,
                    c.Body,
                    c.IsDeleted,
                    c.CreatedAtUtc,
                    c.Version,
                })
                .ToListAsync(ct);

            if (page.Count == 0)
            {
                break;
            }

            var models = page.Select(c => new ReplaceOneModel<GameCommentReadDocument>(
                Builders<GameCommentReadDocument>.Filter.Eq(x => x.CommentId, c.Id),
                new GameCommentReadDocument
                {
                    Id = c.Id,
                    CommentId = c.Id,
                    GameId = c.GameId,
                    GameKey = c.GameKey,
                    ParentCommentId = c.ParentCommentId,
                    Name = c.Name,
                    Body = c.IsDeleted ? "A comment/quote was deleted" : c.Body,
                    IsDeleted = c.IsDeleted,
                    CreatedAtUtc = c.CreatedAtUtc,
                    UpdatedAtUtc = c.CreatedAtUtc,
                    Version = c.Version <= 0 ? 1 : c.Version,
                })
            { IsUpsert = true }).ToList();

            if (pendingWrite is not null)
            {
                await pendingWrite;
            }

            pendingWrite = _mongoReadDbContext.Comments.BulkWriteAsync(
                models, new BulkWriteOptions { IsOrdered = false }, ct);

            skip += BatchSize;
        }

        if (pendingWrite is not null)
        {
            await pendingWrite;
        }
    }

    private sealed record GameRow(
        Guid Id,
        string Key,
        string Name,
        string? Description,
        decimal Price,
        int Discount,
        int UnitInStock,
        int ViewsCount,
        DateTime CreatedAt,
        long Version,
        Guid PublisherId);

    private sealed record ChildRow(Guid GameId, Guid Id, string Name);
}