using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public class PublisherUpdatePayload
{
    [Required]
    public Guid Id { get; set; }

    [Required]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    public string HomePage { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;
}