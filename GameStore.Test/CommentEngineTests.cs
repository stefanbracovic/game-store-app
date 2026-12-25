using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace GameStore.Test;

#pragma warning disable S3881
public class CommentEngineTests : IDisposable
#pragma warning restore S3881
{
    private readonly Mock<ICommentRepository> _commentRepositoryMock;
    private readonly Mock<ICommentBanRepository> _commentBanRepositoryMock;
    private readonly Mock<IOutboxWriter> _outboxWriterMock;
    private readonly GameStoreDbContext _dbContext;
    private readonly CommentEngine _engine;

    public CommentEngineTests()
    {
        _commentRepositoryMock = new Mock<ICommentRepository>();
        _commentBanRepositoryMock = new Mock<ICommentBanRepository>();
        _outboxWriterMock = new Mock<IOutboxWriter>();

        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new GameStoreDbContext(options);

        _engine = new CommentEngine(
            _commentRepositoryMock.Object,
            _commentBanRepositoryMock.Object,
            _outboxWriterMock.Object,
            _dbContext);
    }

    [Fact]
    public async Task AddCommentAsync_ValidRootComment_AddsComment()
    {
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "game-1",
            Name = "Game 1",
        };

        var dto = new AddCommentDto
        {
            Name = "John",
            Body = "Awesome game",
            ParentId = null,
            Action = null,
        };

        _commentRepositoryMock
            .Setup(r => r.GetGameByKeyAsync("game-1"))
            .ReturnsAsync(game);

        _commentBanRepositoryMock
            .Setup(r => r.GetActiveBanByUserNameAsync("John"))
            .ReturnsAsync((CommentBan?)null);

        _commentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Comment>()))
            .Returns(Task.CompletedTask);

        await _engine.AddCommentAsync("game-1", dto, CancellationToken.None);

        _commentRepositoryMock.Verify(
            r => r.AddAsync(It.Is<Comment>(c =>
                c.Name == "John" &&
                c.Body == "Awesome game" &&
                c.GameId == game.Id &&
                c.ParentCommentId == null &&
                c.Action == null &&
                c.QuotedCommentId == null)),
            Times.Once);
    }

    [Fact]
    public async Task AddCommentAsync_Reply_SetsReplyMetadataAndPreservesBody()
    {
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "game-1",
            Name = "Game 1",
        };

        var parentComment = new Comment
        {
            Id = Guid.NewGuid(),
            Name = "Mike",
            Body = "Original comment",
            GameId = game.Id,
        };

        var dto = new AddCommentDto
        {
            Name = "John",
            Body = "Reply text",
            ParentId = parentComment.Id,
            Action = "reply",
        };

        Comment? savedComment = null;

        _commentRepositoryMock
            .Setup(r => r.GetGameByKeyAsync("game-1"))
            .ReturnsAsync(game);

        _commentBanRepositoryMock
            .Setup(r => r.GetActiveBanByUserNameAsync("John"))
            .ReturnsAsync((CommentBan?)null);

        _commentRepositoryMock
            .Setup(r => r.GetByIdAsync(parentComment.Id))
            .ReturnsAsync(parentComment);

        _commentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Comment>()))
            .Callback<Comment>(c => savedComment = c)
            .Returns(Task.CompletedTask);

        await _engine.AddCommentAsync("game-1", dto, CancellationToken.None);

        _commentRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Comment>()), Times.Once);

        Assert.NotNull(savedComment);
        Assert.Equal(CommentAction.Reply, savedComment!.Action);
        Assert.Equal(parentComment.Id, savedComment.ParentCommentId);
        Assert.Equal("Reply text", savedComment.Body);
    }

    [Fact]
    public async Task AddCommentAsync_Quote_AddsFormattedQuote()
    {
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "game-1",
            Name = "Game 1",
        };

        var parentComment = new Comment
        {
            Id = Guid.NewGuid(),
            Name = "Mike",
            Body = "Quoted text",
            GameId = game.Id,
            IsDeleted = false,
        };

        var dto = new AddCommentDto
        {
            Name = "John",
            Body = "My quote reply",
            ParentId = parentComment.Id,
            Action = "quote",
        };

        Comment? savedComment = null;

        _commentRepositoryMock
            .Setup(r => r.GetGameByKeyAsync("game-1"))
            .ReturnsAsync(game);

        _commentBanRepositoryMock
            .Setup(r => r.GetActiveBanByUserNameAsync("John"))
            .ReturnsAsync((CommentBan?)null);

        _commentRepositoryMock
            .Setup(r => r.GetByIdAsync(parentComment.Id))
            .ReturnsAsync(parentComment);

        _commentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Comment>()))
            .Callback<Comment>(c => savedComment = c)
            .Returns(Task.CompletedTask);

        await _engine.AddCommentAsync("game-1", dto, CancellationToken.None);

        _commentRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Comment>()), Times.Once);

        Assert.NotNull(savedComment);
        Assert.Equal(CommentAction.Quote, savedComment!.Action);
        Assert.Equal(parentComment.Id, savedComment.QuotedCommentId);
        Assert.Equal("My quote reply", savedComment.Body);
    }

    [Fact]
    public async Task AddCommentAsync_BannedUser_ThrowsValidationException()
    {
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "game-1",
            Name = "Game 1",
        };

        var dto = new AddCommentDto
        {
            Name = "John",
            Body = "Blocked comment",
        };

        _commentRepositoryMock
            .Setup(r => r.GetGameByKeyAsync("game-1"))
            .ReturnsAsync(game);

        _commentBanRepositoryMock
            .Setup(r => r.GetActiveBanByUserNameAsync("John"))
            .ReturnsAsync(new CommentBan
            {
                Id = Guid.NewGuid(),
                UserName = "John",
                Duration = "1 day",
                ExpiresAtUtc = DateTime.UtcNow.AddDays(1),
            });

        await Assert.ThrowsAsync<ValidationException>(
            () => _engine.AddCommentAsync("game-1", dto, CancellationToken.None));
    }

    [Fact]
    public async Task GetCommentsByGameKeyAsync_ReturnsHierarchy()
    {
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "game-1",
            Name = "Game 1",
        };

        var rootId = Guid.NewGuid();

        var comments = new List<Comment>
        {
            new()
            {
                Id = rootId,
                Name = "John",
                Body = "Root",
                GameId = game.Id,
                ParentCommentId = null,
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Mike",
                Body = "Child",
                GameId = game.Id,
                ParentCommentId = rootId,
            },
        };

        _commentRepositoryMock.Setup(r => r.GetGameByKeyAsync("game-1"))
            .ReturnsAsync(game);
        _commentRepositoryMock.Setup(r => r.GetByGameIdAsync(game.Id))
            .ReturnsAsync(comments);

        var result = await _engine.GetCommentsByGameKeyAsync("game-1");

        Assert.Single(result);
        Assert.Equal("Root", result[0].Body);
        Assert.Single(result[0].ChildComments);
        Assert.Equal("Child", result[0].ChildComments[0].Body);
    }

    [Fact]
    public async Task DeleteCommentAsync_ValidComment_DeletesCommentAndProcessesQuotes()
    {
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Key = "game-1",
            Name = "Game 1",
        };

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            Name = "John",
            Body = "Original",
            GameId = game.Id,
            IsDeleted = false,
        };

        var quoteComment = new Comment
        {
            Id = Guid.NewGuid(),
            Name = "Mike",
            Body = "quoted reply",
            GameId = game.Id,
            QuotedCommentId = comment.Id,
        };

        var updatedComments = new List<Comment>();

        _commentRepositoryMock.Setup(r => r.GetGameByKeyAsync("game-1"))
            .ReturnsAsync(game);
        _commentRepositoryMock.Setup(r => r.GetByIdAsync(comment.Id))
            .ReturnsAsync(comment);
        _commentRepositoryMock.Setup(r => r.GetQuotesByQuotedCommentIdAsync(comment.Id))
            .ReturnsAsync([quoteComment]);
        _commentRepositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Comment>()))
            .Callback<Comment>(updatedComments.Add)
            .Returns(Task.CompletedTask);

        await _engine.DeleteCommentAsync("game-1", comment.Id);

        Assert.True(comment.IsDeleted);
        Assert.Equal("Original", comment.Body);

        _commentRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Comment>()), Times.Once);
        Assert.Contains(updatedComments, c => c.Id == comment.Id);
    }

    [Fact]
    public async Task GetBanDurationsAsync_ReturnsExpectedDurations()
    {
        var result = await _engine.GetBanDurationsAsync(CancellationToken.None);

        Assert.Equal(5, result.Count);
        Assert.Contains("1 hour", result);
        Assert.Contains("1 day", result);
        Assert.Contains("1 week", result);
        Assert.Contains("1 month", result);
        Assert.Contains("permanent", result);
    }

    [Fact]
    public async Task BanUserAsync_ValidDuration_AddsBan()
    {
        var dto = new BanUserDto
        {
            User = "John",
            Duration = "1 month",
        };

        _commentBanRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<CommentBan>()))
            .Returns(Task.CompletedTask);

        await _engine.BanUserAsync(dto, CancellationToken.None);

        _commentBanRepositoryMock.Verify(
            r => r.AddAsync(It.Is<CommentBan>(b =>
                b.UserName == "John" &&
                b.Duration == "1 month" &&
                b.ExpiresAtUtc.HasValue)),
            Times.Once);
    }

    [Fact]
    public async Task BanUserAsync_InvalidDuration_ThrowsValidationException()
    {
        var dto = new BanUserDto
        {
            User = "John",
            Duration = "2 years",
        };

        await Assert.ThrowsAsync<ValidationException>(
            () => _engine.BanUserAsync(dto, CancellationToken.None));
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        GC.SuppressFinalize(this);
    }
}