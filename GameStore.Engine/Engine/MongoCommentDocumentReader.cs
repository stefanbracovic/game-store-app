using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;

namespace GameStore.Engine.Engine;

public sealed class MongoCommentDocumentReader(IMongoReadDbContext mongoContext) : IMongoCommentDocumentReader
{
    private readonly IMongoReadDbContext _mongoContext = mongoContext;

    public async Task<List<GameCommentReadDocument>> GetByGameKeyAsync(
        string gameKey,
        CancellationToken cancellationToken = default)
    {
        return await _mongoContext.Comments
            .Find(x => x.GameKey == gameKey)
            .SortBy(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}