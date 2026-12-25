using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class OutboxRepository(GameStoreDbContext dbContext) : IOutboxRepository
{
    public Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        return dbContext.OutboxMessages.AddAsync(message, cancellationToken).AsTask();
    }

    public Task<List<OutboxMessage>> GetPendingBatchAsync(
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        return dbContext.OutboxMessages
            .Where(x => x.Status == OutboxStatuses.Pending || x.Status == OutboxStatuses.Failed)
            .OrderBy(x => x.OccurredAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}