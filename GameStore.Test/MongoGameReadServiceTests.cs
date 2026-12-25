using System.Reflection;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Xunit;

namespace GameStore.Test;

public class MongoGameReadServiceTests
{
    [Fact]
    public void ParsePageSize_WhenNull_Returns10()
    {
        var result = InvokePrivateStatic<int?>(
            "ParsePageSize",
            [null]);

        Assert.Equal(10, result);
    }

    [Fact]
    public void ParsePageSize_WhenAll_ReturnsNull()
    {
        var result = InvokePrivateStatic<int?>(
            "ParsePageSize",
            "all");

        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    public void ParsePageSize_WhenInvalid_Returns10(string pageCount)
    {
        var result = InvokePrivateStatic<int?>(
            "ParsePageSize",
            pageCount);

        Assert.Equal(10, result);
    }

    [Fact]
    public void ParsePageSize_WhenPositiveNumber_ReturnsParsedValue()
    {
        var result = InvokePrivateStatic<int?>(
            "ParsePageSize",
            "25");

        Assert.Equal(25, result);
    }

    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(1, 10, 1)]
    [InlineData(10, 10, 1)]
    [InlineData(11, 10, 2)]
    [InlineData(99995, 10, 10000)]
    public void CalculateTotalPages_WhenPageSizeProvided_ReturnsCeiling(
        int totalCount,
        int pageSize,
        int expected)
    {
        var result = InvokePrivateStatic<int>(
            "CalculateTotalPages",
            totalCount,
            (int?)pageSize);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 1)]
    [InlineData(100000, 1)]
    public void CalculateTotalPages_WhenPageSizeIsNull_ReturnsOneOrZero(
        int totalCount,
        int expected)
    {
        var result = InvokePrivateStatic<int>(
            "CalculateTotalPages",
            totalCount,
            null);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void BuildFilter_WhenRequestHasNoCriteria_ReturnsEmptyFilter()
    {
        var request = new GameFilterRequest();

        var (filter, isEmpty) = InvokeBuildFilter(request);

        var rendered = RenderFilter(filter);

        Assert.Empty(rendered);
        Assert.True(isEmpty);
    }

    [Fact]
    public void BuildFilter_WhenNameIsShorterThan3Characters_IgnoresNameFilter()
    {
        var request = new GameFilterRequest
        {
            Name = "ab",
        };

        var (filter, isEmpty) = InvokeBuildFilter(request);

        var json = RenderFilter(filter).ToJson();

        Assert.DoesNotContain("NormalizedName", json);
        Assert.True(isEmpty);
    }

    [Fact]
    public void BuildFilter_WhenAllCriteriaProvided_BuildsCombinedFilter()
    {
        var genreId = Guid.NewGuid();
        var platformId = Guid.NewGuid();
        var publisherId = Guid.NewGuid();

        var request = new GameFilterRequest
        {
            Genres = [genreId],
            Platforms = [platformId],
            Publishers = [publisherId],
            MinPrice = 10,
            MaxPrice = 80,
            Name = "  Halo  ",
            DatePublishing = "lastweek",
        };

        var (filter, isEmpty) = InvokeBuildFilter(request);

        var json = RenderFilter(filter).ToJson();

        Assert.Contains("Genres", json);
        Assert.Contains("Platforms", json);
        Assert.Contains("Publisher", json);
        Assert.Contains("Price", json);
        Assert.Contains("$gte", json);
        Assert.Contains("$lte", json);
        Assert.Contains("NormalizedName", json);
        Assert.Contains("halo", json.ToLowerInvariant());
        Assert.Contains("CreatedAt", json);
        Assert.False(isEmpty);
    }

    [Theory]
    [InlineData("lastweek")]
    [InlineData("last week")]
    [InlineData("lastmonth")]
    [InlineData("last month")]
    [InlineData("lastyear")]
    [InlineData("last year")]
    [InlineData("2years")]
    [InlineData("2 years")]
    [InlineData("3years")]
    [InlineData("3 years")]
    public void BuildPublishDateFilter_WhenKnownValue_ReturnsFilter(string value)
    {
        var filter = InvokePrivateStatic<FilterDefinition<GameReadDocument>?>(
            "BuildPublishDateFilter",
            value);

        Assert.NotNull(filter);

        var json = RenderFilter(filter!).ToJson();

        Assert.Contains("CreatedAt", json);
        Assert.Contains("$gte", json);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("unknown")]
    public void BuildPublishDateFilter_WhenUnknownOrBlank_ReturnsNull(string? value)
    {
        var filter = InvokePrivateStatic<FilterDefinition<GameReadDocument>?>(
            "BuildPublishDateFilter",
            value);

        Assert.Null(filter);
    }

    [Theory]
    [InlineData("mostpopular", "ViewsCount", -1, "CreatedAt", -1)]
    [InlineData("most popular", "ViewsCount", -1, "CreatedAt", -1)]
    [InlineData("mostcommented", "CommentsCount", -1, "CreatedAt", -1)]
    [InlineData("most commented", "CommentsCount", -1, "CreatedAt", -1)]
    [InlineData("priceasc", "Price", 1, "Name", 1)]
    [InlineData("price asc", "Price", 1, "Name", 1)]
    [InlineData("price ascending", "Price", 1, "Name", 1)]
    [InlineData("pricedesc", "Price", -1, "Name", 1)]
    [InlineData("price desc", "Price", -1, "Name", 1)]
    [InlineData("price descending", "Price", -1, "Name", 1)]
    [InlineData("new", "CreatedAt", -1, null, null)]
    [InlineData("newest", "CreatedAt", -1, null, null)]
    [InlineData(null, "Name", 1, null, null)]
    [InlineData("", "Name", 1, null, null)]
    [InlineData("unknown", "Name", 1, null, null)]
    public void BuildSort_ReturnsExpectedSort(
        string? sortValue,
        string firstField,
        int firstDirection,
        string? secondField,
        int? secondDirection)
    {
        var request = new GameFilterRequest
        {
            Sort = sortValue,
        };

        var sort = InvokePrivateStatic<SortDefinition<GameReadDocument>>(
            "BuildSort",
            request);

        var rendered = RenderSort(sort);

        Assert.Equal(firstDirection, rendered[firstField].AsInt32);

        if (secondField is null)
        {
            Assert.Single(rendered);
        }
        else
        {
            Assert.Equal(secondDirection!.Value, rendered[secondField].AsInt32);
        }
    }

    [Fact]
    public void MapGame_WhenPublisherExists_MapsPublisherId()
    {
        var publisherId = Guid.NewGuid();

        var document = new GameReadDocument
        {
            GameId = Guid.NewGuid(),
            Name = "Halo",
            Key = "halo",
            Description = "Sci-fi shooter",
            Price = 59.99m,
            UnitInStock = 8,
            Discount = 5,
            Publisher = new PublisherReadDocument
            {
                Id = publisherId,
                CompanyName = "Xbox Game Studios",
            },
        };

        var result = InvokePrivateStatic<GameDto>(
            "MapGame",
            document);

        Assert.Equal(document.GameId, result.Id);
        Assert.Equal("Halo", result.Name);
        Assert.Equal("halo", result.Key);
        Assert.Equal("Sci-fi shooter", result.Description);
        Assert.Equal(59.99m, result.Price);
        Assert.Equal(8, result.UnitInStock);
        Assert.Equal(5, result.Discount);
        Assert.Equal(publisherId, result.PublisherId);
    }

    [Fact]
    public void MapGame_WhenPublisherMissing_UsesGuidEmpty()
    {
        var document = new GameReadDocument
        {
            GameId = Guid.NewGuid(),
            Name = "Halo",
            Key = "halo",
            Description = "Sci-fi shooter",
            Price = 59.99m,
            UnitInStock = 8,
            Discount = 5,
            Publisher = null!,
        };

        var result = InvokePrivateStatic<GameDto>(
            "MapGame",
            document);

        Assert.Equal(Guid.Empty, result.PublisherId);
    }

    [Fact]
    public void MapListItem_MapsFields_AndUsesEmptyStringForNullDescription()
    {
        var gameId = Guid.NewGuid();

        var projection = CreateProjection(
            gameId,
            name: "Halo",
            key: "halo",
            description: null,
            price: 59.99m,
            discount: 5,
            unitInStock: 8);

        var result = InvokePrivateStatic<GameListItemResponse>(
            "MapListItem",
            projection);

        Assert.Equal(gameId, result.Id);
        Assert.Equal("Halo", result.Name);
        Assert.Equal("halo", result.Key);
        Assert.Equal(string.Empty, result.Description);
        Assert.Equal(59.99m, result.Price);
        Assert.Equal(8, result.UnitInStock);
        Assert.Equal(5, result.Discount);
    }

    [Fact]
    public void MapListItem_WhenDescriptionProvided_KeepsDescription()
    {
        var projection = CreateProjection(
            Guid.NewGuid(),
            name: "Halo",
            key: "halo",
            description: "Sci-fi shooter",
            price: 10m,
            discount: 0,
            unitInStock: 1);

        var result = InvokePrivateStatic<GameListItemResponse>(
            "MapListItem",
            projection);

        Assert.Equal("Sci-fi shooter", result.Description);
    }

    private static object CreateProjection(
        Guid gameId,
        string name,
        string key,
        string? description,
        decimal price,
        int discount,
        int unitInStock)
    {
        var type = typeof(MongoGameReadService).GetNestedType(
            "GameListProjection",
            BindingFlags.NonPublic);

        Assert.NotNull(type);

        var instance = Activator.CreateInstance(type!)!;

        type!.GetProperty("GameId")!.SetValue(instance, gameId);
        type.GetProperty("Name")!.SetValue(instance, name);
        type.GetProperty("Key")!.SetValue(instance, key);
        type.GetProperty("Description")!.SetValue(instance, description);
        type.GetProperty("Price")!.SetValue(instance, price);
        type.GetProperty("Discount")!.SetValue(instance, discount);
        type.GetProperty("UnitInStock")!.SetValue(instance, unitInStock);

        return instance;
    }

    private static (FilterDefinition<GameReadDocument> Filter, bool IsEmpty) InvokeBuildFilter(
        GameFilterRequest request)
    {
        var method = typeof(MongoGameReadService).GetMethod(
            "BuildFilter",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        var args = new object?[] { request, false };
        var filter = (FilterDefinition<GameReadDocument>)method!.Invoke(null, args)!;

        return (filter, (bool)args[1]!);
    }

    private static T InvokePrivateStatic<T>(
        string methodName,
        params object?[]? args)
    {
        var method = typeof(MongoGameReadService).GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        var result = method!.Invoke(null, args);
        return (T)result!;
    }

    private static BsonDocument RenderFilter(FilterDefinition<GameReadDocument> filter)
    {
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<GameReadDocument>();

        return filter.Render(new RenderArgs<GameReadDocument>(serializer, registry));
    }

    private static BsonDocument RenderSort(SortDefinition<GameReadDocument> sort)
    {
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = registry.GetSerializer<GameReadDocument>();

        return sort.Render(new RenderArgs<GameReadDocument>(serializer, registry));
    }
}