using GameStore.Engine.DTO;
using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Engine.Engine.QueryPipeline;

public sealed class GameFilteringStep : IGameQueryStep
{
    public IQueryable<Game> Apply(IQueryable<Game> query, GameFilterRequest request)
    {
        query = ApplyGenresFilter(query, request.Genres);
        query = ApplyPlatformsFilter(query, request.Platforms);
        query = ApplyPublishersFilter(query, request.Publishers);
        query = ApplyMinPriceFilter(query, request.MinPrice);
        query = ApplyMaxPriceFilter(query, request.MaxPrice);
        query = ApplyNameFilter(query, request.Name);
        query = ApplyDatePublishingFilter(query, request.DatePublishing);

        return query;
    }

    private static IQueryable<Game> ApplyGenresFilter(IQueryable<Game> query, List<Guid>? genres)
    {
        return genres == null || genres.Count == 0
            ? query
            : query.Where(g => g.GameGenres.Any(gg => genres.Contains(gg.GenreId)));
    }

    private static IQueryable<Game> ApplyPlatformsFilter(IQueryable<Game> query, List<Guid>? platforms)
    {
        return platforms == null || platforms.Count == 0
            ? query
            : query.Where(g => g.GamePlatforms.Any(gp => platforms.Contains(gp.PlatformId)));
    }

    private static IQueryable<Game> ApplyPublishersFilter(IQueryable<Game> query, List<Guid>? publishers)
    {
        return publishers == null || publishers.Count == 0
            ? query
            : query.Where(g => publishers.Contains(g.PublisherId));
    }

    private static IQueryable<Game> ApplyMinPriceFilter(IQueryable<Game> query, decimal? minPrice)
    {
        return minPrice.HasValue
            ? query.Where(g => g.Price >= minPrice.Value)
            : query;
    }

    private static IQueryable<Game> ApplyMaxPriceFilter(IQueryable<Game> query, decimal? maxPrice)
    {
        return maxPrice.HasValue
            ? query.Where(g => g.Price <= maxPrice.Value)
            : query;
    }

    private static IQueryable<Game> ApplyNameFilter(IQueryable<Game> query, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return query;
        }

        var normalizedName = name.Trim().ToLowerInvariant();

        return normalizedName.Length < 3
            ? query
            : query.Where(g => EF.Functions.Like(g.Name.ToLower(), $"%{normalizedName}%"));
    }

    private static IQueryable<Game> ApplyDatePublishingFilter(IQueryable<Game> query, string? datePublishing)
    {
        if (string.IsNullOrWhiteSpace(datePublishing))
        {
            return query;
        }

        var fromDate = ResolveDatePublishing(datePublishing);

        return fromDate.HasValue
            ? query.Where(g => g.CreatedAt >= fromDate.Value)
            : query;
    }

    private static DateTime? ResolveDatePublishing(string value)
    {
        var now = DateTime.UtcNow;

        return value.Trim().ToLowerInvariant() switch
        {
            "last week" => now.AddDays(-7),
            "last month" => now.AddMonths(-1),
            "last year" => now.AddYears(-1),
            "2 years" => now.AddYears(-2),
            "3 years" => now.AddYears(-3),
            _ => null,
        };
    }
}