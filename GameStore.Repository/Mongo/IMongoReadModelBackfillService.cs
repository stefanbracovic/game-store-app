namespace GameStore.Repository.Mongo;

public interface IMongoReadModelBackfillService
{
    Task RunInitialSyncAsync(CancellationToken cancellationToken = default);
}