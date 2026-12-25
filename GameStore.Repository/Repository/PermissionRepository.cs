using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class PermissionRepository(GameStoreDbContext context) : IPermissionRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task<List<string>> GetPermissionNamesByUserIdAsync(Guid userId)
    {
        return await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions.Select(rp => rp.Permission.ToString()))
            .Distinct()
            .ToListAsync();
    }
}