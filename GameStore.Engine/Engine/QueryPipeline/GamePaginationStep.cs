using System.Linq.Expressions;
using GameStore.Engine.DTO;
using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Engine.Engine.QueryPipeline;

public sealed class GamePaginationStep : IGamePaginationStep
{
    private const int DefaultPageSize = 10;
    private static readonly string[] AllowedPaginationOptions = ["10", "20", "50", "100", "all"];

    public async Task<PagedGamesResponse> ApplyAsync(
        IQueryable<Game> query,
        GameFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var normalizedPageCount = NormalizePageCount(request.PageCount);

        query = query.AsNoTracking();

        var totalCount = await query.CountAsync(cancellationToken);

        if (totalCount == 0)
        {
            return new PagedGamesResponse
            {
                Games = [],
                TotalPages = 0,
                CurrentPage = 1,
            };
        }

        if (normalizedPageCount == "all")
        {
            var allGames = await query
                .Select(MapToListItemResponse())
                .ToListAsync(cancellationToken);

            return new PagedGamesResponse
            {
                Games = allGames,
                TotalPages = 1,
                CurrentPage = 1,
            };
        }

        var pageSize = int.Parse(normalizedPageCount);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        page = Math.Min(page, totalPages);

        var games = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToListItemResponse())
            .ToListAsync(cancellationToken);

        return new PagedGamesResponse
        {
            Games = games,
            TotalPages = totalPages,
            CurrentPage = page,
        };
    }

    private static string NormalizePageCount(string? pageCount)
    {
        var normalized = string.IsNullOrWhiteSpace(pageCount)
            ? DefaultPageSize.ToString()
            : pageCount.Trim().ToLowerInvariant();

        return AllowedPaginationOptions.Contains(normalized)
            ? normalized
            : DefaultPageSize.ToString();
    }

    private static Expression<Func<Game, GameListItemResponse>> MapToListItemResponse()
    {
        return game => new GameListItemResponse
        {
            Id = game.Id,
            Description = game.Description ?? string.Empty,
            Key = game.Key,
            Name = game.Name,
            Price = game.Price,
            Discount = game.Discount,
            UnitInStock = game.UnitInStock,
        };
    }
}