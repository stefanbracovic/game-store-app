using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface IPlatformRepository
{
    Task<Platform?> GetByIdAsync(Guid id);

    Task<IEnumerable<Platform>> GetAllPlatformsAsync();

    Task<bool> ExistsByTypeAsync(string type);

    Task AddAsync(Platform platform);

    Task<bool> DeleteByIdAsync(Guid id);

    Task UpdateAsync(Platform platform);

    Task<bool> PlatformExistsAsync(Guid id);
}
