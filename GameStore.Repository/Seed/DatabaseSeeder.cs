// GameStore.Repository/Seed/DatabaseSeeder.cs
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;

namespace GameStore.Repository.Seed;

public class DatabaseSeeder(GameStoreDbContext context)
{
    private readonly GameStoreDbContext _context = context;

    public async Task SeedAsync()
    {
        await SeedRolesAsync();
        await SeedRolePermissionsAsync();
    }

    private async Task SeedRolesAsync()
    {
        if (_context.Roles.Any())
        {
            return;
        }

        _context.Roles.AddRange(
            new Role { Id = Guid.NewGuid(), Name = "Administrator" },
            new Role { Id = Guid.NewGuid(), Name = "Manager" },
            new Role { Id = Guid.NewGuid(), Name = "Moderator" },
            new Role { Id = Guid.NewGuid(), Name = "User" },
            new Role { Id = Guid.NewGuid(), Name = "Guest" });

        await _context.SaveChangesAsync();
    }

    private async Task SeedRolePermissionsAsync()
    {
        if (_context.RolePermissions.Any())
        {
            return;
        }

        var administrator = _context.Roles.Single(r => r.Name == "Administrator");
        var manager = _context.Roles.Single(r => r.Name == "Manager");
        var moderator = _context.Roles.Single(r => r.Name == "Moderator");
        var user = _context.Roles.Single(r => r.Name == "User");
        var guest = _context.Roles.Single(r => r.Name == "Guest");

        Add(
            guest,
            Permission.ViewGame);

        Add(
            user,
            Permission.ViewGame,
            Permission.CommentGame,
            Permission.BuyGame);

        Add(
            moderator,
            Permission.ViewGame,
            Permission.CommentGame,
            Permission.BuyGame,
            Permission.ManageComments,
            Permission.BanUsersFromCommenting);

        Add(
            manager,
            Permission.ViewGame,
            Permission.CommentGame,
            Permission.BuyGame,
            Permission.ManageComments,
            Permission.BanUsersFromCommenting,
            Permission.AddGame,
            Permission.UpdateGame,
            Permission.DeleteGame,
            Permission.EditOrders,
            Permission.ViewOrderHistory,
            Permission.ShipPaidOrders);

        Add(
            administrator,
            Permission.ViewGame,
            Permission.CommentGame,
            Permission.BuyGame,
            Permission.ManageComments,
            Permission.BanUsersFromCommenting,
            Permission.AddGame,
            Permission.UpdateGame,
            Permission.DeleteGame,
            Permission.EditOrders,
            Permission.ViewOrderHistory,
            Permission.ShipPaidOrders,
            Permission.ManageUsers,
            Permission.ManageRoles,
            Permission.ViewDeletedGames,
            Permission.EditDeletedGames);

        await _context.SaveChangesAsync();
    }

    private void Add(Role role, params Permission[] permissions)
    {
        foreach (var permission in permissions.Distinct())
        {
            _context.RolePermissions.Add(new RolePermission
            {
                Id = Guid.NewGuid(),
                RoleId = role.Id,
                Permission = permission,
            });
        }
    }
}