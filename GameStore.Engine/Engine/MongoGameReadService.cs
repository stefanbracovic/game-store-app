using System.Text.RegularExpressions;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Bson;
using MongoDB.Driver;

namespace GameStore.Engine.Engine;

public sealed class MongoGameReadService(IMongoReadDbContext mongoContext) : IGameReadService
{
    private readonly IMongoReadDbContext _mongoContext = mongoContext;

    public async Task<PagedGamesResponse> GetGamesAsync(
        GameFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        request ??= new GameFilterRequest();

        var filter = BuildFilter(request, out var isEmptyFilter);
        var sort = BuildSort(request);

        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = ParsePageSize(request.PageCount);

        var countTask = isEmptyFilter
            ? _mongoContext.Games.EstimatedDocumentCountAsync(cancellationToken: cancellationToken)
            : _mongoContext.Games.CountDocumentsAsync(filter, cancellationToken: cancellationToken);

        var find = _mongoContext.Games.Find(filter).Sort(sort);
        if (pageSize is { } size)
        {
            find = find.Skip((page - 1) * size).Limit(size);
        }

        var itemsTask = find
            .Project(d => new GameListProjection
            {
                GameId = d.GameId,
                Name = d.Name,
                Key = d.Key,
                Description = d.Description,
                Price = d.Price,
                Discount = d.Discount,
                UnitInStock = d.UnitInStock,
            })
            .ToListAsync(cancellationToken);

        await Task.WhenAll(countTask, itemsTask);

        var totalCount = (int)await countTask;
        var items = await itemsTask;

        return new PagedGamesResponse
        {
            Games = [.. items.Select(MapListItem)],
            CurrentPage = page,
            TotalPages = CalculateTotalPages(totalCount, pageSize),
        };
    }

    public async Task<GameDto?> GetByKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var document = await _mongoContext.Games
            .Find(x => x.Key == key)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null ? null : MapGame(document);
    }

    public async Task<GameDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var document = await _mongoContext.Games
            .Find(x => x.GameId == id)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null ? null : MapGame(document);
    }

    public async Task<List<GenreDto>> GetGenresByGameKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var document = await _mongoContext.Games
            .Find(x => x.Key == key)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null
            ? []
            : [.. document.Genres
            .Select(x => new GenreDto
            {
                Id = x.Id,
                Name = x.Name,
                ParentGenreId = null,
            })];
    }

    public async Task<List<PlatformDto>> GetPlatformsByGameKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var document = await _mongoContext.Games
            .Find(x => x.Key == key)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null
            ? []
            : [.. document.Platforms
            .Select(x => new PlatformDto
            {
                Id = x.Id,
                Type = x.Type,
            })];
    }

    private static int CalculateTotalPages(int totalCount, int? pageSize)
    {
        if (pageSize is null || pageSize.Value <= 0)
        {
            return totalCount > 0 ? 1 : 0;
        }

        return (int)Math.Ceiling(totalCount / (double)pageSize.Value);
    }

    private static FilterDefinition<GameReadDocument> BuildFilter(
        GameFilterRequest request,
        out bool isEmpty)
    {
        var builder = Builders<GameReadDocument>.Filter;
        var filters = new List<FilterDefinition<GameReadDocument>>();

        if (request.Genres is { Count: > 0 })
        {
            filters.Add(builder.In("Genres.Id", request.Genres));
        }

        if (request.Platforms is { Count: > 0 })
        {
            filters.Add(builder.In("Platforms.Id", request.Platforms));
        }

        if (request.Publishers is { Count: > 0 })
        {
            filters.Add(builder.In("Publisher.Id", request.Publishers));
        }

        if (request.MinPrice.HasValue)
        {
            filters.Add(builder.Gte(x => x.Price, request.MinPrice.Value));
        }

        if (request.MaxPrice.HasValue)
        {
            filters.Add(builder.Lte(x => x.Price, request.MaxPrice.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Name) && request.Name.Trim().Length >= 3)
        {
            var normalized = Regex.Escape(request.Name.Trim().ToLowerInvariant());
            filters.Add(builder.Regex(
                x => x.NormalizedName,
                new BsonRegularExpression(normalized)));
        }

        var publishDateFilter = BuildPublishDateFilter(request.DatePublishing);
        if (publishDateFilter is not null)
        {
            filters.Add(publishDateFilter);
        }

        isEmpty = filters.Count == 0;

        return isEmpty
            ? builder.Empty
            : builder.And(filters);
    }

    private static FilterDefinition<GameReadDocument>? BuildPublishDateFilter(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var today = DateTime.UtcNow.Date;
        var builder = Builders<GameReadDocument>.Filter;

        return value.Trim().ToLowerInvariant() switch
        {
            "lastweek" or "last week" => builder.Gte(x => x.CreatedAt, today.AddDays(-7)),
            "lastmonth" or "last month" => builder.Gte(x => x.CreatedAt, today.AddMonths(-1)),
            "lastyear" or "last year" => builder.Gte(x => x.CreatedAt, today.AddYears(-1)),
            "2years" or "2 years" => builder.Gte(x => x.CreatedAt, today.AddYears(-2)),
            "3years" or "3 years" => builder.Gte(x => x.CreatedAt, today.AddYears(-3)),
            _ => null,
        };
    }

    private static SortDefinition<GameReadDocument> BuildSort(GameFilterRequest request)
    {
        var builder = Builders<GameReadDocument>.Sort;

        return request.Sort?.Trim().ToLowerInvariant() switch
        {
            "mostpopular" or "most popular" => builder.Descending(x => x.ViewsCount).Descending(x => x.CreatedAt),
            "mostcommented" or "most commented" => builder.Descending(x => x.CommentsCount).Descending(x => x.CreatedAt),
            "priceasc" or "price asc" or "price ascending" => builder.Ascending(x => x.Price).Ascending(x => x.Name),
            "pricedesc" or "price desc" or "price descending" => builder.Descending(x => x.Price).Ascending(x => x.Name),
            "new" or "newest" => builder.Descending(x => x.CreatedAt),
            _ => builder.Ascending(x => x.Name),
        };
    }

    private static int? ParsePageSize(string? pageCount)
    {
        if (string.IsNullOrWhiteSpace(pageCount))
        {
            return 10;
        }

        if (pageCount.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return int.TryParse(pageCount, out var parsed) && parsed > 0
            ? parsed
            : 10;
    }

    private static GameDto MapGame(GameReadDocument document)
    {
        return new GameDto
        {
            Id = document.GameId,
            Name = document.Name,
            Key = document.Key,
            Description = document.Description,
            Price = document.Price,
            UnitInStock = document.UnitInStock,
            Discount = document.Discount,
            PublisherId = document.Publisher?.Id ?? Guid.Empty,
        };
    }

    private static GameListItemResponse MapListItem(GameListProjection projection)
    {
        return new GameListItemResponse
        {
            Id = projection.GameId,
            Name = projection.Name,
            Key = projection.Key,
            Description = projection.Description ?? string.Empty,
            Price = projection.Price,
            Discount = projection.Discount,
            UnitInStock = projection.UnitInStock,
        };
    }

    private sealed class GameListProjection
    {
        public Guid GameId { get; set; }

        public string Name { get; set; } = null!;

        public string Key { get; set; } = null!;

        public string? Description { get; set; }

        public decimal Price { get; set; }

        public int Discount { get; set; }

        public int UnitInStock { get; set; }
    }
}