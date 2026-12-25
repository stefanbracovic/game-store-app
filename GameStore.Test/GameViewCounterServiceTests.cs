using GameStore.Engine.Engine;
using GameStore.Repository;
using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GameStore.Test;

[Collection("GameViewCounterServiceTests")]
public sealed class GameViewCounterServiceTests
{
    [Fact]
    public async Task IncrementAsync_WithNullOrWhiteSpaceKey_ShouldDoNothing()
    {
        using var provider = CreateProvider();
        var haloKey = $"halo-{Guid.NewGuid():N}";

        await SeedGameAsync(provider, haloKey, 0);

        var sut = CreateSut(provider);

        await sut.IncrementAsync(null!);
        await sut.IncrementAsync(string.Empty);
        await sut.IncrementAsync("   ");

        var halo = await GetGameAsync(provider, haloKey);

        Assert.Equal(0, halo.ViewsCount);
    }

    [Fact]
    public async Task IncrementAsync_WhenQueueHasLessThanTenItems_ShouldNotFlush()
    {
        using var provider = CreateProvider();
        var haloKey = $"halo-{Guid.NewGuid():N}";

        await SeedGameAsync(provider, haloKey, 0);

        var sut = CreateSut(provider);

        for (var i = 0; i < 9; i++)
        {
            await sut.IncrementAsync(haloKey);
        }

        var halo = await GetGameAsync(provider, haloKey);

        Assert.Equal(0, halo.ViewsCount);
    }

    [Fact]
    public async Task IncrementAsync_WhenTenItemsReached_ShouldFlushAndAggregateCounts()
    {
        using var provider = CreateProvider();
        var haloKey = $"halo-{Guid.NewGuid():N}";
        var doomKey = $"doom-{Guid.NewGuid():N}";
        var missingKey = $"missing-{Guid.NewGuid():N}";

        await SeedGameAsync(provider, haloKey, 0);
        await SeedGameAsync(provider, doomKey, 5);

        var sut = CreateSut(provider);

        var keys = new[]
        {
            haloKey, haloKey, doomKey, haloKey, missingKey,
            doomKey, haloKey, haloKey, haloKey, haloKey,
        };

        foreach (var key in keys)
        {
            await sut.IncrementAsync(key);
        }

        await WaitForViewsAsync(provider, haloKey, 7);
        await WaitForViewsAsync(provider, doomKey, 7);

        var halo = await GetGameAsync(provider, haloKey);
        var doom = await GetGameAsync(provider, doomKey);

        Assert.Equal(7, halo.ViewsCount);
        Assert.Equal(7, doom.ViewsCount);
    }

    [Fact]
    public async Task IncrementAsync_WhenTwentyItemsAreQueued_ShouldFlushTwice()
    {
        using var provider = CreateProvider();
        var haloKey = $"halo-{Guid.NewGuid():N}";

        await SeedGameAsync(provider, haloKey, 0);

        var sut = CreateSut(provider);

        for (var i = 0; i < 20; i++)
        {
            await sut.IncrementAsync(haloKey);
        }

        await WaitForViewsAsync(provider, haloKey, 20);

        var halo = await GetGameAsync(provider, haloKey);

        Assert.Equal(20, halo.ViewsCount);
    }

    private static GameViewCounterService CreateSut(IServiceProvider provider)
        => new(provider.GetRequiredService<IServiceScopeFactory>());

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        var dbRoot = new InMemoryDatabaseRoot();
        var dbName = $"gamestore-tests-{Guid.NewGuid():N}";

        services.AddSingleton(dbRoot);

        services.AddDbContext<GameStoreDbContext>((sp, options) =>
            options.UseInMemoryDatabase(
                dbName,
                sp.GetRequiredService<InMemoryDatabaseRoot>()));

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
        });
    }

    private static async Task SeedGameAsync(IServiceProvider provider, string key, int viewsCount)
    {
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();

        dbContext.Game.Add(new Game
        {
            Id = Guid.NewGuid(),
            Name = key,
            Key = key,
            Description = "test",
            Price = 10m,
            UnitInStock = 1,
            Discount = 0,
            PublisherId = Guid.NewGuid(),
            ViewsCount = viewsCount,
        });

        await dbContext.SaveChangesAsync();
    }

    private static async Task<Game> GetGameAsync(IServiceProvider provider, string key)
    {
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();

        var game = await dbContext.Game
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == key);

        Assert.NotNull(game);
        return game!;
    }

    private static async Task WaitForViewsAsync(
        IServiceProvider provider,
        string key,
        int expectedViews,
        int timeoutMs = 2000)
    {
        var startedAt = DateTime.UtcNow;

        while (DateTime.UtcNow - startedAt < TimeSpan.FromMilliseconds(timeoutMs))
        {
            var game = await GetGameAsync(provider, key);

            if (game.ViewsCount == expectedViews)
            {
                return;
            }

            await Task.Delay(50);
        }

        var current = await GetGameAsync(provider, key);
        Assert.Equal(expectedViews, current.ViewsCount);
    }
}