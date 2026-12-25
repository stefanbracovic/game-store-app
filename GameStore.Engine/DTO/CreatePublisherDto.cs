using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public class CreatePublisherDto
{
    [Required]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    public string HomePage { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;
}
