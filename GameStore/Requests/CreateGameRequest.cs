using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GameStore.Requests;

public class CreateGameRequest
{
    [Required]
    public CreateGameBodyRequest Game { get; set; } = null!;

    public string? Image { get; set; }

    [Required]
    public List<Guid> Genres { get; set; } = [];

    [Required]
    public List<Guid> Platforms { get; set; } = [];

    [Required]
    [JsonRequired]
    public Guid Publisher { get; set; }
}
