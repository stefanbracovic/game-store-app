using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;

namespace GameStore.Engine.Engine;

public sealed class CommentReadService(IMongoReadDbContext mongoReadDbContext) : ICommentReadService
{
    private const string DeletedCommentMessage = "A comment/quote was deleted";

    private readonly IMongoReadDbContext _mongoReadDbContext = mongoReadDbContext;

    public async Task<List<CommentDto>> GetCommentsByGameKeyAsync(
        string gameKey,
        CancellationToken cancellationToken = default)
    {
        var comments = await _mongoReadDbContext.Comments
            .Find(x => x.GameKey == gameKey)
            .SortBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.CommentId)
            .ToListAsync(cancellationToken);

        var commentMap = comments.ToDictionary(x => x.CommentId);

        var dtoMap = new Dictionary<Guid, CommentDto>();

        foreach (var comment in comments)
        {
            dtoMap[comment.CommentId] = new CommentDto
            {
                Id = comment.CommentId,
                Name = comment.Name,
                Body = BuildDisplayBody(comment, commentMap),
                ParentId = comment.ParentCommentId,
                IsDeleted = comment.IsDeleted,
                ChildComments = [],
            };
        }

        var rootComments = new List<CommentDto>();

        foreach (var comment in comments)
        {
            var dto = dtoMap[comment.CommentId];

            if (comment.ParentCommentId.HasValue &&
                dtoMap.TryGetValue(comment.ParentCommentId.Value, out var parentDto))
            {
                parentDto.ChildComments.Add(dto);
            }
            else
            {
                rootComments.Add(dto);
            }
        }

        return rootComments;
    }

    private static string BuildDisplayBody(
    GameCommentReadDocument comment,
    Dictionary<Guid, GameCommentReadDocument> commentMap)
    {
        if (comment.IsDeleted)
        {
            return DeletedCommentMessage;
        }

        if (string.Equals(comment.Action, "Reply", StringComparison.OrdinalIgnoreCase) &&
            comment.ParentCommentId.HasValue &&
            commentMap.TryGetValue(comment.ParentCommentId.Value, out var parent))
        {
            var parentName = parent.IsDeleted
                ? DeletedCommentMessage
                : parent.Name;

            return $"{parentName}, {comment.Body}";
        }

        if (string.Equals(comment.Action, "Quote", StringComparison.OrdinalIgnoreCase) &&
            comment.QuotedCommentId.HasValue &&
            commentMap.TryGetValue(comment.QuotedCommentId.Value, out var quoted))
        {
            var quotedText = quoted.IsDeleted
                ? DeletedCommentMessage
                : quoted.Body;

            return $"{quotedText}, {comment.Body}";
        }

        return comment.Body;
    }
}