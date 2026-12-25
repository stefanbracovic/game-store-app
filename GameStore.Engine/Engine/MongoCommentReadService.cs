using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;

namespace GameStore.Engine.Engine;

public sealed class MongoCommentReadService(IMongoReadDbContext mongoContext) : ICommentReadService
{
    private readonly IMongoReadDbContext _mongoContext = mongoContext;

    public async Task<List<CommentDto>> GetCommentsByGameKeyAsync(
        string gameKey,
        CancellationToken cancellationToken = default)
    {
        var documents = await _mongoContext.Comments
            .Find(x => x.GameKey == gameKey)
            .SortBy(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var dtoById = documents.ToDictionary(
            x => x.CommentId,
            MapComment);

        var roots = new List<CommentDto>();

        foreach (var document in documents.OrderBy(x => x.CreatedAtUtc))
        {
            var dto = dtoById[document.CommentId];

            if (document.ParentCommentId.HasValue &&
                dtoById.TryGetValue(document.ParentCommentId.Value, out var parent))
            {
                parent.ChildComments.Add(dto);
            }
            else
            {
                roots.Add(dto);
            }
        }

        return roots;
    }

    private static CommentDto MapComment(GameCommentReadDocument document)
    {
        return new CommentDto
        {
            Id = document.CommentId,
            Name = document.Name,
            Body = document.Body,
            ParentId = document.ParentCommentId,
            ChildComments = [],
        };
    }
}