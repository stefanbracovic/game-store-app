namespace GameStore.Repository.Entities;

public class Genre
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public Guid? ParentGenreId { get; set; }

    public Genre ParentGenre { get; set; } = default!;

    public ICollection<Genre> SubGenres { get; set; } = [];

    public ICollection<GameGenre> GameGenres { get; set; } = [];

    public long Version { get; set; }
}