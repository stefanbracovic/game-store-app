using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GameStore.Requests;

public class CreateGameBodyRequest
{
    [Required]
    public string Name { get; set; } = null!;

    [Required]
    public string Key { get; set; } = null!;

    [Required]
    public string Description { get; set; } = null!;

    [Required]
    [JsonRequired]
    public decimal Price { get; set; }

    [Required]
    [JsonRequired]
    public int UnitInStock { get; set; }

    [Required]
    [JsonRequired]
    public int Discount { get; set; }
}
