using GameStore.Engine.Engine;
using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace GameStore.Test;

public class MongoCommentDocumentReaderTests
{
    [Fact]
    public async Task GetByGameKeyAsync_ShouldReturnCommentsForGameKey()
    {
        var mongoContext = new Mock<IMongoReadDbContext>();
        var commentsCollection = new Mock<IMongoCollection<GameCommentReadDocument>>();
        var cursor = CreateCursor(
            new GameCommentReadDocument
            {
                Id = Guid.NewGuid(),
                GameKey = "halo",
                CreatedAtUtc = new DateTime(2024, 1, 1, 10, 0, 0, DateTimeKind.Utc),
            },
            new GameCommentReadDocument
            {
                Id = Guid.NewGuid(),
                GameKey = "halo",
                CreatedAtUtc = new DateTime(2024, 1, 1, 11, 0, 0, DateTimeKind.Utc),
            });

        mongoContext
            .SetupGet(x => x.Comments)
            .Returns(commentsCollection.Object);

        commentsCollection
            .Setup(x => x.FindAsync(
                It.IsAny<FilterDefinition<GameCommentReadDocument>>(),
                It.IsAny<FindOptions<GameCommentReadDocument, GameCommentReadDocument>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cursor.Object);

        var sut = new MongoCommentDocumentReader(mongoContext.Object);

        var result = await sut.GetByGameKeyAsync("halo");

        Assert.Equal(2, result.Count);
        Assert.All(result, x => Assert.Equal("halo", x.GameKey));
        Assert.Equal(
            [
                new DateTime(2024, 1, 1, 10, 0, 0, DateTimeKind.Utc),
                new DateTime(2024, 1, 1, 11, 0, 0, DateTimeKind.Utc),
            ],
            result.Select(x => x.CreatedAtUtc).ToArray());
    }

    [Fact]
    public async Task GetByGameKeyAsync_WhenNoCommentsExist_ShouldReturnEmptyList()
    {
        var mongoContext = new Mock<IMongoReadDbContext>();
        var commentsCollection = new Mock<IMongoCollection<GameCommentReadDocument>>();
        var cursor = CreateCursor();

        mongoContext
            .SetupGet(x => x.Comments)
            .Returns(commentsCollection.Object);

        commentsCollection
            .Setup(x => x.FindAsync(
                It.IsAny<FilterDefinition<GameCommentReadDocument>>(),
                It.IsAny<FindOptions<GameCommentReadDocument, GameCommentReadDocument>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cursor.Object);

        var sut = new MongoCommentDocumentReader(mongoContext.Object);

        var result = await sut.GetByGameKeyAsync("missing-game");

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    private static Mock<IAsyncCursor<GameCommentReadDocument>> CreateCursor(
        params GameCommentReadDocument[] documents)
    {
        var cursor = new Mock<IAsyncCursor<GameCommentReadDocument>>();

        cursor
            .SetupSequence(x => x.MoveNextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        cursor
            .SetupGet(x => x.Current)
            .Returns(documents);

        return cursor;
    }
}