using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface ISyncHealthService
{
    Task<SyncHealthDto> GetHealthAsync(CancellationToken cancellationToken = default);
}