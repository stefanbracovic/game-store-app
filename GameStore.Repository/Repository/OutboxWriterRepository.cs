using System.Text.Json;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;

namespace GameStore.Repository.Repository;

public class OutboxWriterRepository(
    GameStoreDbContext dbContext,
    JsonSerializerOptions jsonSerializerOptions) : IOutboxWriter
{
    public Task AddAsync<T>(
        string eventType,
        Guid aggregateId,
        string aggregateType,
        long version,
        T payload,
        CancellationToken cancellationToken = default)
    {
        var message = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            AggregateId = aggregateId,
            AggregateType = aggregateType,
            Version = version,
            Payload = JsonSerializer.Serialize(payload, jsonSerializerOptions),
            OccurredAtUtc = DateTime.UtcNow,
            Status = OutboxStatuses.Pending,
            RetryCount = 0,
        };

        return dbContext.OutboxMessages.AddAsync(message, cancellationToken).AsTask();
    }
}