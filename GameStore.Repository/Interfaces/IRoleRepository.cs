using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface IRoleRepository
{
    Task<List<Role>> GetAllAsync();

    Task<Role?> GetByIdAsync(Guid id);

    Task AddAsync(Role role);

    Task UpdateAsync(Role role);

    Task DeleteAsync(Role role);

    Task SaveChangesAsync();

    Task<bool> ExistsByNameAsync(string name);

    Task RemovePermissionsAsync(Guid roleId);

    Task AddPermissionsAsync(IEnumerable<RolePermission> permissions);
}