using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace GameStore.Test;

public static class CommentMongoExtensions
{
    public static void SetupCommentFind(
    this Mock<IMongoCollection<GameCommentReadDocument>> mock,
    Mock<IFindFluent<GameCommentReadDocument, GameCommentReadDocument>> fluent)
    {
        mock.Setup(x => x.Find(
                It.IsAny<FilterDefinition<GameCommentReadDocument>>(),
                It.IsAny<FindOptions>()))
            .Returns(fluent.Object);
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
