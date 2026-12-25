using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface IUserRepository
{
    Task<List<User>> GetUsersAsync();

    Task<User?> GetByIdAsync(Guid id);

    Task<User?> GetByEmailAsync(string email);

    Task CreateAsync(User user);

    Task<List<Role>> GetRolesAsync(Guid userId);

    Task AssignRolesAsync(Guid userId, IEnumerable<Guid> roleIds);

    Task SaveChangesAsync();
}