// GameStore.Engine/Engine/PermissionEngine.cs
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Enums;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Engine.Engine;

public class PermissionEngine(GameStoreDbContext context) : IPermissionEngine
{
    private readonly GameStoreDbContext _context = context;

    public async Task<HashSet<Permission>> GetEffectivePermissionsAsync(Guid userId)
    {
        var permissions = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions.Select(rp => rp.Permission))
            .Distinct()
            .ToListAsync();

        return [.. permissions];
    }
}