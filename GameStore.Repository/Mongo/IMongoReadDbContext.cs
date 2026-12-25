using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;

namespace GameStore.Repository.Mongo;

public interface IMongoReadDbContext
{
    IMongoCollection<GameReadDocument> Games { get; }

    IMongoCollection<GameCommentReadDocument> Comments { get; }
}