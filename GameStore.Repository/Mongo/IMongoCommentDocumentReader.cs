using GameStore.Repository.Mongo.Documents;

namespace GameStore.Repository.Mongo;

public interface IMongoCommentDocumentReader
{
    Task<List<GameCommentReadDocument>> GetByGameKeyAsync(
        string gameKey,
        CancellationToken cancellationToken = default);
}