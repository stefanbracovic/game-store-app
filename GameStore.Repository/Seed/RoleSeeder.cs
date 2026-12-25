using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Seed;

public static class RoleSeeder
{
    public static async Task SeedAsync(GameStoreDbContext context)
    {
        if (await context.Roles.AnyAsync())
        {
            return;
        }

        var roles = new[]
        {
            new Role
            {
                Id = Guid.NewGuid(),
                Name = "Administrator",
            },
            new Role
            {
                Id = Guid.NewGuid(),
                Name = "Manager",
            },
            new Role
            {
                Id = Guid.NewGuid(),
                Name = "Moderator",
            },
            new Role
            {
                Id = Guid.NewGuid(),
                Name = "User",
            },
            new Role
            {
                Id = Guid.NewGuid(),
                Name = "Guest",
            },
        };

        await context.Roles.AddRangeAsync(roles);
        await context.SaveChangesAsync();
    }
}