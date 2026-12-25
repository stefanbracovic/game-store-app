using System.Collections.Concurrent;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameStore.Engine.Engine;

public class GameViewCounterService(IServiceScopeFactory scopeFactory) : IGameViewCounterService
{
    private readonly ConcurrentQueue<string> _queue = new();
    private readonly object _lock = new();

    public async Task IncrementAsync(string gameKey)
    {
        if (string.IsNullOrWhiteSpace(gameKey))
        {
            return;
        }

        _queue.Enqueue(gameKey);

        if (_queue.Count < 10)
        {
            return;
        }

        await FlushAsync();
    }

    private async Task FlushAsync()
    {
        lock (_lock)
        {
            if (_queue.Count < 10)
            {
                return;
            }
        }

        var groupedKeys = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        while (_queue.TryDequeue(out var key))
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            groupedKeys[key] = groupedKeys.TryGetValue(key, out var currentCount)
                ? currentCount + 1
                : 1;
        }

        if (groupedKeys.Count == 0)
        {
            return;
        }

        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();

        var keys = groupedKeys.Keys.ToList();

        var games = await dbContext.Game
            .Where(g => keys.Contains(g.Key))
            .ToListAsync();

        foreach (var game in games)
        {
            if (groupedKeys.TryGetValue(game.Key, out var increment))
            {
                game.ViewsCount += increment;
            }
        }

        await dbContext.SaveChangesAsync();
    }
}