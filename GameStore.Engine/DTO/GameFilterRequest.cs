namespace GameStore.Engine.DTO;

public sealed class GameFilterRequest
{
    public List<Guid>? Genres { get; set; }

    public List<Guid>? Platforms { get; set; }

    public List<Guid>? Publishers { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public string? Name { get; set; }

    public string? DatePublishing { get; set; }

    public string? Sort { get; set; }

    public int Page { get; set; } = 1;

    public string? PageCount { get; set; } = "10";

    public string? Trigger { get; set; }
}