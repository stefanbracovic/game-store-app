using System.ComponentModel.DataAnnotations;

namespace GameStore.Requests;

public class GenrePayload
{
    [Required]
    public string Name { get; set; } = null!;

    public string? Id { get; set; }

    public string? ParentGenreId { get; set; }
}
