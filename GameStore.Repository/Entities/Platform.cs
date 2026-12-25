namespace GameStore.Repository.Entities;

public class Platform
{
    public Guid Id { get; set; }

    public string Type { get; set; } = null!;

    public ICollection<GamePlatform> GamePlatforms { get; set; } = [];

    public long Version { get; set; }
}