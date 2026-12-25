using GameStore.Repository.Enums;

namespace GameStore.Engine.Interfaces;

public interface IPermissionEngine
{
    Task<HashSet<Permission>> GetEffectivePermissionsAsync(Guid userId);
}