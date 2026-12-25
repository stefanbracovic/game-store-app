using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace GameStore.Test;

public static class MongoBackfillExtensions
{
    public static void SetupReplaceGame(this Mock<IMongoCollection<GameReadDocument>> mock)
    {
        mock.Setup(x => x.ReplaceOneAsync(
                It.IsAny<FilterDefinition<GameReadDocument>>(),
                It.IsAny<GameReadDocument>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReplaceOneResult.Acknowledged(1, 1, null));
    }

    public static void SetupReplaceComment(this Mock<IMongoCollection<GameCommentReadDocument>> mock)
    {
        mock.Setup(x => x.ReplaceOneAsync(
                It.IsAny<FilterDefinition<GameCommentReadDocument>>(),
                It.IsAny<GameCommentReadDocument>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReplaceOneResult.Acknowledged(1, 1, null));
    }

    public static void VerifyReplaceGame(this Mock<IMongoCollection<GameReadDocument>> mock, Times times)
    {
        mock.Verify(
            x => x.ReplaceOneAsync(
            It.IsAny<FilterDefinition<GameReadDocument>>(),
            It.IsAny<GameReadDocument>(),
            It.IsAny<ReplaceOptions>(),
            It.IsAny<CancellationToken>()),
            times);
    }

    public static void VerifyReplaceComment(this Mock<IMongoCollection<GameCommentReadDocument>> mock, Times times)
    {
        mock.Verify(
            x => x.ReplaceOneAsync(
            It.IsAny<FilterDefinition<GameCommentReadDocument>>(),
            It.IsAny<GameCommentReadDocument>(),
            It.IsAny<ReplaceOptions>(),
            It.IsAny<CancellationToken>()),
            times);
    }
}
