using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public class CreateGenreDto
{
    [Required]
    public string Name { get; set; } = null!;

    public Guid? ParentGenreId { get; set; }
}
