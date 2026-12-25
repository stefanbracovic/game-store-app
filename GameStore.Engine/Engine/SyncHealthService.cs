using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Engine.Engine;

public sealed class SyncHealthService(GameStoreDbContext dbContext) : ISyncHealthService
{
    private readonly GameStoreDbContext _dbContext = dbContext;

    public async Task<SyncHealthDto> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        // Latest outbox message overall
        var latest = await _dbContext.OutboxMessages
            .OrderByDescending(x => x.OccurredAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        // Last successfully processed (Status = Processed)
        var lastProcessed = await _dbContext.OutboxMessages
            .Where(x => x.Status == OutboxStatuses.Processed)
            .OrderByDescending(x => x.OccurredAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var pendingCount = await _dbContext.OutboxMessages
            .CountAsync(x => x.Status == OutboxStatuses.Pending, cancellationToken);

        var failedCount = await _dbContext.OutboxMessages
            .CountAsync(x => x.Status == OutboxStatuses.Failed, cancellationToken);

        var deadLetterCount = await _dbContext.OutboxMessages
            .CountAsync(x => x.Status == OutboxStatuses.DeadLetter, cancellationToken);

        double? lagSeconds = null;
        if (latest is not null && lastProcessed is not null)
        {
            lagSeconds = (latest.OccurredAtUtc - lastProcessed.OccurredAtUtc).TotalSeconds;
        }

        return new SyncHealthDto
        {
            LastProcessedOutboxId = lastProcessed?.Id,
            LastProcessedOccurredAtUtc = lastProcessed?.OccurredAtUtc,
            LatestOutboxId = latest?.Id,
            LatestOccurredAtUtc = latest?.OccurredAtUtc,
            LagSeconds = lagSeconds,
            PendingCount = pendingCount,
            FailedCount = failedCount,
            DeadLetterCount = deadLetterCount,
        };
    }
}