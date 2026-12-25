namespace GameStore.Repository.Interfaces;

public interface IPermissionRepository
{
    Task<List<string>> GetPermissionNamesByUserIdAsync(Guid userId);
}