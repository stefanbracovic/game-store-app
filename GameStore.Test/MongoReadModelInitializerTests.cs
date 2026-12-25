using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace GameStore.Test;

public class MongoReadModelInitializerTests
{
    private readonly Mock<IMongoReadDbContext> _mongoContext = new();
    private readonly Mock<IMongoCollection<GameReadDocument>> _gamesCollection = new();
    private readonly Mock<IMongoCollection<GameCommentReadDocument>> _commentsCollection = new();
    private readonly Mock<IMongoIndexManager<GameReadDocument>> _gameIndexes = new();
    private readonly Mock<IMongoIndexManager<GameCommentReadDocument>> _commentIndexes = new();
    private static readonly string[] Value = ["idx1", "idx2"];
    private static readonly string[] ValueValue = ["idx1", "idx2"];

    public MongoReadModelInitializerTests()
    {
        _mongoContext.SetupGet(x => x.Games).Returns(_gamesCollection.Object);
        _mongoContext.SetupGet(x => x.Comments).Returns(_commentsCollection.Object);

        _gamesCollection.SetupGet(x => x.Indexes).Returns(_gameIndexes.Object);
        _commentsCollection.SetupGet(x => x.Indexes).Returns(_commentIndexes.Object);
    }

    [Fact]
    public async Task InitializeAsync_CreatesGameAndCommentIndexes()
    {
        _gameIndexes.Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<GameReadDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Value);

        _commentIndexes.Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<GameCommentReadDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValueValue);

        var initializer = new MongoReadModelInitializer(_mongoContext.Object);

        await initializer.InitializeAsync();

        _gameIndexes.Verify(
            x => x.CreateManyAsync(
            It.IsAny<IEnumerable<CreateIndexModel<GameReadDocument>>>(),
            It.IsAny<CancellationToken>()),
            Times.Once);

        _commentIndexes.Verify(
            x => x.CreateManyAsync(
            It.IsAny<IEnumerable<CreateIndexModel<GameCommentReadDocument>>>(),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
