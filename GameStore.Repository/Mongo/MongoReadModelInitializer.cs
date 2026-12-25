using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;

namespace GameStore.Repository.Mongo;

public sealed class MongoReadModelInitializer(IMongoReadDbContext context)
{
    private readonly IMongoReadDbContext _context = context;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await CreateGamesIndexesAsync(cancellationToken);
        await CreateCommentsIndexesAsync(cancellationToken);
    }

    private async Task CreateGamesIndexesAsync(CancellationToken cancellationToken)
    {
        var gameIndexes = new List<CreateIndexModel<GameReadDocument>>
        {
            new(
                Builders<GameReadDocument>.IndexKeys.Ascending(x => x.GameId),
                new CreateIndexOptions { Unique = true }),

            new(
                Builders<GameReadDocument>.IndexKeys.Ascending(x => x.Key),
                new CreateIndexOptions { Unique = true }),

            new(Builders<GameReadDocument>.IndexKeys.Ascending(x => x.NormalizedName)),

            new(Builders<GameReadDocument>.IndexKeys.Ascending("Publisher.Id")),

            new(Builders<GameReadDocument>.IndexKeys.Ascending("Genres.Id")),

            new(Builders<GameReadDocument>.IndexKeys.Ascending("Platforms.Id")),

            new(Builders<GameReadDocument>.IndexKeys.Descending(x => x.CreatedAt)),

            new(Builders<GameReadDocument>.IndexKeys.Descending(x => x.ViewsCount)),

            new(Builders<GameReadDocument>.IndexKeys.Descending(x => x.CommentsCount)),

            new(Builders<GameReadDocument>.IndexKeys.Ascending(x => x.Name)),

            new(Builders<GameReadDocument>.IndexKeys
                .Ascending(x => x.Price).Ascending(x => x.Name)),

            new(Builders<GameReadDocument>.IndexKeys
                .Descending(x => x.ViewsCount).Descending(x => x.CreatedAt)),

            new(Builders<GameReadDocument>.IndexKeys
                .Descending(x => x.CommentsCount).Descending(x => x.CreatedAt)),
        };

        await _context.Games.Indexes.CreateManyAsync(gameIndexes, cancellationToken);
    }

    private async Task CreateCommentsIndexesAsync(CancellationToken cancellationToken)
    {
        var commentIndexes = new List<CreateIndexModel<GameCommentReadDocument>>
        {
            new(
                Builders<GameCommentReadDocument>.IndexKeys.Ascending(x => x.CommentId),
                new CreateIndexOptions { Unique = true }),

            new(Builders<GameCommentReadDocument>.IndexKeys.Ascending(x => x.GameId)),

            new(Builders<GameCommentReadDocument>.IndexKeys.Ascending(x => x.GameKey)),

            new(Builders<GameCommentReadDocument>.IndexKeys.Ascending(x => x.ParentCommentId)),

            new(Builders<GameCommentReadDocument>.IndexKeys.Descending(x => x.CreatedAtUtc)),
        };

        await _context.Comments.Indexes.CreateManyAsync(commentIndexes, cancellationToken);
    }
}