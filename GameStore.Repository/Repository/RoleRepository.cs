using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class RoleRepository(GameStoreDbContext context) : IRoleRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task<List<Role>> GetAllAsync()
    {
        return await _context.Roles
            .Include(r => r.RolePermissions)
            .ToListAsync();
    }

    public async Task<Role?> GetByIdAsync(Guid id)
    {
        return await _context.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task AddAsync(Role role)
    {
        await _context.Roles.AddAsync(role);
    }

    public Task UpdateAsync(Role role)
    {
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Role role)
    {
        _context.Roles.Remove(role);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        return await _context.Roles.AnyAsync(r => r.Name == name);
    }

    public async Task RemovePermissionsAsync(Guid roleId)
    {
        var permissions = await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync();

        _context.RolePermissions.RemoveRange(permissions);
    }

    public async Task AddPermissionsAsync(IEnumerable<RolePermission> permissions)
    {
        await _context.RolePermissions.AddRangeAsync(permissions);
    }
}