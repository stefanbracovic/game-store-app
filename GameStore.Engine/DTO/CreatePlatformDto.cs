using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public class CreatePlatformDto
{
    [Required]
    public string Type { get; set; } = null!;
}
