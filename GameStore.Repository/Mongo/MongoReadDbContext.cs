using GameStore.Repository.Mongo.Documents;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace GameStore.Repository.Mongo;

public sealed class MongoReadDbContext : IMongoReadDbContext
{
    private readonly IMongoDatabase _database;
    private readonly MongoReadModelOptions _options;

    public MongoReadDbContext(
        IMongoClient mongoClient,
        IOptions<MongoReadModelOptions> options)
    {
        _options = options.Value;
        _database = mongoClient.GetDatabase(_options.DatabaseName);
    }

    public IMongoCollection<GameReadDocument> Games =>
        _database.GetCollection<GameReadDocument>(_options.GamesCollection);

    public IMongoCollection<GameCommentReadDocument> Comments =>
        _database.GetCollection<GameCommentReadDocument>(_options.CommentsCollection);
}