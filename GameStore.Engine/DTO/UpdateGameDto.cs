using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GameStore.Engine.DTO;

public class UpdateGameDto
{
    [Required]
    public Guid Id { get; set; }

    [Required]
    public string Name { get; set; }

    [Required]
    public string Key { get; set; }

    public string? Description { get; set; }

    [Required]
    public decimal Price { get; set; }

    [Required]
    public int UnitInStock { get; set; }

    [Required]
    public int Discount { get; set; }

    public string? Image { get; set; }

    [Required]
    [JsonPropertyName("publisher")]
    public Guid PublisherId { get; set; }

    public List<Guid> Genres { get; set; } = [];

    public List<Guid> Platforms { get; set; } = [];
}
