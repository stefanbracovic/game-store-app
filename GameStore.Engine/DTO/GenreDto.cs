namespace GameStore.Engine.DTO;

public class GenreDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public Guid? ParentGenreId { get; set; }
}
