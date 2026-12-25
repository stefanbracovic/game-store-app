using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine.Outbox;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;

namespace GameStore.Engine.Engine;

public class CommentEngine(
    ICommentRepository commentRepository,
    ICommentBanRepository commentBanRepository,
    IOutboxWriter outboxWriter,
    GameStoreDbContext dbContext) : ICommentEngine
{
    private const string DeletedCommentMessage = "A comment/quote was deleted";

    private static readonly List<string> BanDurations =
    [
        "1 hour",
        "1 day",
        "1 week",
        "1 month",
        "permanent",
    ];

    private readonly ICommentRepository _commentRepository = commentRepository;
    private readonly ICommentBanRepository _commentBanRepository = commentBanRepository;
    private readonly IOutboxWriter _outboxWriter = outboxWriter;
    private readonly GameStoreDbContext _dbContext = dbContext;

    public async Task AddCommentAsync(string gameKey, AddCommentDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Body))
        {
            throw new ValidationException("All comment fields are required.");
        }

        var game = await _commentRepository.GetGameByKeyAsync(gameKey)
            ?? throw new NotFoundException($"Game '{gameKey}' not found.");

        var activeBan = await _commentBanRepository.GetActiveBanByUserNameAsync(dto.Name.Trim());
        if (activeBan is not null)
        {
            throw new ValidationException("User is banned from adding comments.");
        }

        CommentAction? action = null;
        Guid? quotedCommentId = null;

        if (dto.ParentId.HasValue)
        {
            var parentComment = await _commentRepository.GetByIdAsync(dto.ParentId.Value)
                ?? throw new NotFoundException("Parent comment not found.");

            if (parentComment.GameId != game.Id)
            {
                throw new ValidationException("Parent comment does not belong to the specified game.");
            }

            if (string.IsNullOrWhiteSpace(dto.Action))
            {
                throw new ValidationException("Action is required for reply or quote.");
            }

            if (dto.Action.Equals("reply", StringComparison.OrdinalIgnoreCase))
            {
                action = CommentAction.Reply;
            }
            else if (dto.Action.Equals("quote", StringComparison.OrdinalIgnoreCase))
            {
                action = CommentAction.Quote;
                quotedCommentId = parentComment.Id;
            }
            else
            {
                throw new ValidationException("Invalid action. Allowed values are reply or quote.");
            }
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            Name = dto.Name.Trim(),
            Body = dto.Body.Trim(),
            ParentCommentId = dto.ParentId,
            GameId = game.Id,
            IsDeleted = false,
            Action = action,
            QuotedCommentId = quotedCommentId,
            CreatedAtUtc = DateTime.UtcNow,
            Version = 1,
        };

        await _commentRepository.AddAsync(comment);

        var commentAddedEvent = new CommentAddedEvent
        {
            EventId = Guid.NewGuid(),
            CommentId = comment.Id,
            GameId = game.Id,
            GameKey = game.Key,
            ParentCommentId = comment.ParentCommentId,
            QuotedCommentId = comment.QuotedCommentId,
            Name = comment.Name,
            Body = comment.Body,
            Action = comment.Action?.ToString(),
            IsDeleted = comment.IsDeleted,
            CreatedAtUtc = comment.CreatedAtUtc,
            Version = comment.Version,
        };

        await _outboxWriter.AddAsync(OutboxEventTypes.CommentAdded, comment.Id, "Comment", comment.Version, commentAddedEvent, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<CommentDto>> GetCommentsByGameKeyAsync(string gameKey)
    {
        var game = await _commentRepository.GetGameByKeyAsync(gameKey)
            ?? throw new NotFoundException($"Game '{gameKey}' not found.");

        var comments = await _commentRepository.GetByGameIdAsync(game.Id);
        var commentMap = comments.ToDictionary(c => c.Id);

        var dtoMap = new Dictionary<Guid, CommentDto>();

        foreach (var comment in comments)
        {
            dtoMap[comment.Id] = new CommentDto
            {
                Id = comment.Id,
                Name = comment.Name,
                Body = BuildDisplayBody(comment, commentMap),
                ChildComments = [],
            };
        }

        var rootComments = new List<CommentDto>();

        foreach (var comment in comments)
        {
            var dto = dtoMap[comment.Id];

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

    public async Task DeleteCommentAsync(string gameKey, Guid commentId)
    {
        var game = await _commentRepository.GetGameByKeyAsync(gameKey)
            ?? throw new NotFoundException($"Game '{gameKey}' not found.");

        var comment = await _commentRepository.GetByIdAsync(commentId)
            ?? throw new NotFoundException("Comment not found.");

        if (comment.GameId != game.Id)
        {
            throw new NotFoundException("Comment not found for this game.");
        }

        if (comment.IsDeleted)
        {
            return;
        }

        comment.IsDeleted = true;
        comment.Version++;

        await _commentRepository.UpdateAsync(comment);

        var commentDeletedEvent = new CommentDeletedEvent
        {
            EventId = Guid.NewGuid(),
            CommentId = comment.Id,
            GameId = comment.GameId,
            DeletedAtUtc = DateTime.UtcNow,
            Version = comment.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.CommentDeleted,
            comment.Id,
            "Comment",
            comment.Version,
            commentDeletedEvent);

        await _dbContext.SaveChangesAsync();
    }

    public async Task UpdateCommentAsync(string gameKey, Guid commentId, string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ValidationException("Comment body is required.");
        }

        var game = await _commentRepository.GetGameByKeyAsync(gameKey)
            ?? throw new NotFoundException($"Game '{gameKey}' not found.");

        var comment = await _commentRepository.GetByIdAsync(commentId)
            ?? throw new NotFoundException("Comment not found.");

        if (comment.GameId != game.Id)
        {
            throw new NotFoundException("Comment not found for this game.");
        }

        if (comment.IsDeleted)
        {
            throw new ValidationException("Deleted comment cannot be updated.");
        }

        comment.Body = body.Trim();
        comment.Version++;

        await _commentRepository.UpdateAsync(comment);

        var commentUpdatedEvent = new CommentUpdatedEvent
        {
            EventId = Guid.NewGuid(),
            CommentId = comment.Id,
            GameId = comment.GameId,
            GameKey = game.Key,
            ParentCommentId = comment.ParentCommentId,
            QuotedCommentId = comment.QuotedCommentId,
            Name = comment.Name,
            Body = comment.Body,
            Action = comment.Action?.ToString(),
            IsDeleted = comment.IsDeleted,
            UpdatedAtUtc = DateTime.UtcNow,
            Version = comment.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.CommentUpdated,
            comment.Id,
            "Comment",
            comment.Version,
            commentUpdatedEvent);

        await _dbContext.SaveChangesAsync();
    }

    public Task<List<string>> GetBanDurationsAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(BanDurations);
    }

    public async Task BanUserAsync(BanUserDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.User) || string.IsNullOrWhiteSpace(dto.Duration))
        {
            throw new ValidationException("User and duration are required.");
        }

        if (!BanDurations.Contains(dto.Duration, StringComparer.OrdinalIgnoreCase))
        {
            throw new ValidationException("Invalid ban duration.");
        }

        var normalizedDuration = BanDurations
            .First(d => d.Equals(dto.Duration, StringComparison.OrdinalIgnoreCase));

        DateTime? expiresAtUtc = normalizedDuration switch
        {
            "1 hour" => DateTime.UtcNow.AddHours(1),
            "1 day" => DateTime.UtcNow.AddDays(1),
            "1 week" => DateTime.UtcNow.AddDays(7),
            "1 month" => DateTime.UtcNow.AddMonths(1),
            "permanent" => null,
            _ => throw new ValidationException("Invalid ban duration."),
        };

        var ban = new CommentBan
        {
            Id = Guid.NewGuid(),
            UserName = dto.User.Trim(),
            Duration = normalizedDuration,
            ExpiresAtUtc = expiresAtUtc,
            CreatedAtUtc = DateTime.UtcNow,
        };

        await _commentBanRepository.AddAsync(ban);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string BuildDisplayBody(Comment comment, Dictionary<Guid, Comment> comments)
    {
        if (comment.IsDeleted)
        {
            return DeletedCommentMessage;
        }

        var body = comment.Body;

        if (comment.Action == CommentAction.Reply &&
            comment.ParentCommentId.HasValue &&
            comments.TryGetValue(comment.ParentCommentId.Value, out var parent))
        {
            var parentName = parent.IsDeleted ? DeletedCommentMessage : parent.Name;
            return $"{parentName}, {body}";
        }

        if (comment.Action == CommentAction.Quote &&
            comment.QuotedCommentId.HasValue &&
            comments.TryGetValue(comment.QuotedCommentId.Value, out var quoted))
        {
            var quotedText = quoted.IsDeleted ? DeletedCommentMessage : quoted.Body;
            return $"{quotedText}, {body}";
        }

        return body;
    }
}