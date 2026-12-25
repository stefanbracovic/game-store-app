namespace GameStore.Repository.Mongo;

public class MongoGameReadModel
{
    public Guid Id { get; set; }

    public Guid GameId { get; set; }

    public string Key { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string NormalizedName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int Discount { get; set; }

    public int UnitInStock { get; set; }

    public MongoPublisher Publisher { get; set; } = null!;

    public List<MongoGenre> Genres { get; set; } = [];

    public List<MongoPlatform> Platforms { get; set; } = [];

    public int ViewsCount { get; set; }

    public int CommentsCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime LastSyncedAt { get; set; }

    public long Version { get; set; } = 1;
}
