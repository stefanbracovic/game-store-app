using GameStore.Repository;
using GameStore.Repository.Seed;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GameStore.Test;

public class BigDataSeederTests
{
    [Fact]
    public async Task SeedAsync_CreatesRequestedNumberOfGames_WithLinkedData()
    {
        using var db = CreateDb();
        var seeder = new BigDataSeeder(db);

        await seeder.SeedAsync(25);

        Assert.Equal(25, await db.Game.CountAsync());
        Assert.Equal(25, await db.Game.Select(g => g.Key).Distinct().CountAsync());
        Assert.Equal(25, await db.GameGenre.Select(x => x.GameId).Distinct().CountAsync());
        Assert.Equal(25, await db.GamePlatform.Select(x => x.GameId).Distinct().CountAsync());
        Assert.Equal(50, await db.Publisher.CountAsync());
        Assert.True(await db.Genre.CountAsync() >= 10);
        Assert.True(await db.Platform.CountAsync() >= 7);
        Assert.True(await db.Genre.AnyAsync(g => g.ParentGenreId != null));
    }

    [Fact]
    public async Task SeedAsync_PopulatesAllGameFields()
    {
        using var db = CreateDb();
        var seeder = new BigDataSeeder(db);

        await seeder.SeedAsync(10);

        var games = await db.Game.AsNoTracking().ToListAsync();

        Assert.All(games, g =>
        {
            Assert.False(string.IsNullOrWhiteSpace(g.Name));
            Assert.False(string.IsNullOrWhiteSpace(g.Key));
            Assert.False(string.IsNullOrWhiteSpace(g.Description));
            Assert.True(g.Price > 0);
            Assert.True(g.UnitInStock >= 0);
            Assert.Equal(1, g.Version);
            Assert.False(g.IsDeleted);
            Assert.NotEqual(Guid.Empty, g.PublisherId);
        });
    }

    [Fact]
    public async Task SeedAsync_WhenTargetAlreadyReached_DoesNothing()
    {
        using var db = CreateDb();
        var seeder = new BigDataSeeder(db);

        await seeder.SeedAsync(15);
        await seeder.SeedAsync(15);

        Assert.Equal(15, await db.Game.CountAsync());
        Assert.Equal(50, await db.Publisher.CountAsync());
    }

    [Fact]
    public async Task SeedAsync_WhenTargetIncreased_AddsOnlyMissingGames()
    {
        using var db = CreateDb();
        var seeder = new BigDataSeeder(db);

        await seeder.SeedAsync(10);
        await seeder.SeedAsync(25);

        Assert.Equal(25, await db.Game.CountAsync());
        Assert.Equal(25, await db.Game.Select(g => g.Key).Distinct().CountAsync());
    }

    [Fact]
    public async Task SeedAsync_WithMoreThanOneBatch_CreatesAllGames()
    {
        using var db = CreateDb();
        var seeder = new BigDataSeeder(db);

        await seeder.SeedAsync(2_100);

        Assert.Equal(2_100, await db.Game.CountAsync());
    }

    private static GameStoreDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<GameStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new GameStoreDbContext(options);
    }
}