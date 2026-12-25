using System.Reflection;
using GameStore.Engine.Engine;
using GameStore.Repository.Mongo.Documents;
using Xunit;

namespace GameStore.Test;

public sealed class CommentReadServiceTests
{
    [Fact]
    public void BuildDisplayBody_WhenCommentIsDeleted_ShouldReturnDeletedMessage()
    {
        var comment = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Alice",
            Body = "Original body",
            IsDeleted = true,
        };

        var result = InvokeBuildDisplayBody(comment, []);

        Assert.Equal("A comment/quote was deleted", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenReplyToExistingParent_ShouldPrefixParentName()
    {
        var parentId = Guid.NewGuid();

        var parent = new GameCommentReadDocument
        {
            CommentId = parentId,
            Name = "Alice",
            Body = "Parent body",
            IsDeleted = false,
        };

        var reply = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "Reply body",
            Action = "Reply",
            ParentCommentId = parentId,
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [parentId] = parent,
            [reply.CommentId] = reply,
        };

        var result = InvokeBuildDisplayBody(reply, commentMap);

        Assert.Equal("Alice, Reply body", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenReplyToDeletedParent_ShouldPrefixDeletedMessage()
    {
        var parentId = Guid.NewGuid();

        var parent = new GameCommentReadDocument
        {
            CommentId = parentId,
            Name = "Alice",
            Body = "Parent body",
            IsDeleted = true,
        };

        var reply = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "Reply body",
            Action = "Reply",
            ParentCommentId = parentId,
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [parentId] = parent,
            [reply.CommentId] = reply,
        };

        var result = InvokeBuildDisplayBody(reply, commentMap);

        Assert.Equal("A comment/quote was deleted, Reply body", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenReplyParentIsMissing_ShouldReturnOriginalBody()
    {
        var reply = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "Reply body",
            Action = "Reply",
            ParentCommentId = Guid.NewGuid(),
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [reply.CommentId] = reply,
        };

        var result = InvokeBuildDisplayBody(reply, commentMap);

        Assert.Equal("Reply body", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenQuoteExistingComment_ShouldPrefixQuotedBody()
    {
        var quotedId = Guid.NewGuid();

        var quoted = new GameCommentReadDocument
        {
            CommentId = quotedId,
            Name = "Alice",
            Body = "Quoted body",
            IsDeleted = false,
        };

        var quote = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "My comment",
            Action = "Quote",
            QuotedCommentId = quotedId,
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [quotedId] = quoted,
            [quote.CommentId] = quote,
        };

        var result = InvokeBuildDisplayBody(quote, commentMap);

        Assert.Equal("Quoted body, My comment", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenQuoteDeletedComment_ShouldPrefixDeletedMessage()
    {
        var quotedId = Guid.NewGuid();

        var quoted = new GameCommentReadDocument
        {
            CommentId = quotedId,
            Name = "Alice",
            Body = "Quoted body",
            IsDeleted = true,
        };

        var quote = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "My comment",
            Action = "Quote",
            QuotedCommentId = quotedId,
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [quotedId] = quoted,
            [quote.CommentId] = quote,
        };

        var result = InvokeBuildDisplayBody(quote, commentMap);

        Assert.Equal("A comment/quote was deleted, My comment", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenQuotedCommentIsMissing_ShouldReturnOriginalBody()
    {
        var quote = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "My comment",
            Action = "Quote",
            QuotedCommentId = Guid.NewGuid(),
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [quote.CommentId] = quote,
        };

        var result = InvokeBuildDisplayBody(quote, commentMap);

        Assert.Equal("My comment", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenCommentIsPlain_ShouldReturnOriginalBody()
    {
        var comment = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Alice",
            Body = "Plain body",
            Action = null,
            IsDeleted = false,
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [comment.CommentId] = comment,
        };

        var result = InvokeBuildDisplayBody(comment, commentMap);

        Assert.Equal("Plain body", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenActionIsReplyButParentIdIsNull_ShouldReturnOriginalBody()
    {
        var comment = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "Reply body",
            Action = "Reply",
            ParentCommentId = null,
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [comment.CommentId] = comment,
        };

        var result = InvokeBuildDisplayBody(comment, commentMap);

        Assert.Equal("Reply body", result);
    }

    [Fact]
    public void BuildDisplayBody_WhenActionIsQuoteButQuotedCommentIdIsNull_ShouldReturnOriginalBody()
    {
        var comment = new GameCommentReadDocument
        {
            CommentId = Guid.NewGuid(),
            Name = "Bob",
            Body = "Quote body",
            Action = "Quote",
            QuotedCommentId = null,
        };

        var commentMap = new Dictionary<Guid, GameCommentReadDocument>
        {
            [comment.CommentId] = comment,
        };

        var result = InvokeBuildDisplayBody(comment, commentMap);

        Assert.Equal("Quote body", result);
    }

    private static string InvokeBuildDisplayBody(
        GameCommentReadDocument comment,
        Dictionary<Guid, GameCommentReadDocument> commentMap)
    {
        var method = typeof(CommentReadService).GetMethod(
            "BuildDisplayBody",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        var result = method!.Invoke(null, [comment, commentMap]);

        Assert.IsType<string>(result);
        return (string)result!;
    }
}