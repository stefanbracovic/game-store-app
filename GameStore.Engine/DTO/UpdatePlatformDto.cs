using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public class UpdatePlatformDto
{
    [Required]
    public Guid Id { get; set; }

    [Required]
    public string Type { get; set; } = null!;
}
