using GameStore.Engine.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace GameStore.Middleware;

public sealed class TotalGamesCountMiddleware(RequestDelegate next, IMemoryCache cache)
{
    private const string HeaderName = "x-total-numbers-of-games";
    private const string CacheKey = "total-games-count";

    private readonly RequestDelegate _next = next;
    private readonly IMemoryCache _cache = cache;

    public async Task InvokeAsync(HttpContext context, IGameEngine gameEngine)
    {
        if (!_cache.TryGetValue(CacheKey, out int total))
        {
            total = await gameEngine.GetTotalGamesCountAsync();

            _cache.Set(CacheKey, total, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1),
            });
        }

        context.Response.Headers[HeaderName] = total.ToString();

        await _next(context);
    }
}
