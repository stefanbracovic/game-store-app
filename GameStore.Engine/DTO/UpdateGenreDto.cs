using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public class UpdateGenreDto
{
    [Required]
    public Guid Id { get; set; }

    [Required]
    public string Name { get; set; } = null!;

    public string? ParentGenreId { get; set; }
}
