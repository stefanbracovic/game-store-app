namespace GameStore.Repository.Interfaces;

public interface IOutboxWriter
{
    Task AddAsync<T>(
        string eventType,
        Guid aggregateId,
        string aggregateType,
        long version,
        T payload,
        CancellationToken cancellationToken = default);
}