namespace GameStore.Repository.Entities;

public class Game
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string Key { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int UnitInStock { get; set; }

    public int Discount { get; set; }

    public DateTime CreatedAt { get; set; }

    public int ViewsCount { get; set; }

    public long Version { get; set; }

    public bool IsDeleted { get; set; }

    public Guid PublisherId { get; set; }

    public Publisher Publisher { get; set; } = null!;

    public ICollection<GameGenre> GameGenres { get; set; } = [];

    public ICollection<GamePlatform> GamePlatforms { get; set; } = [];

    public ICollection<Comment> Comments { get; set; } = [];
}