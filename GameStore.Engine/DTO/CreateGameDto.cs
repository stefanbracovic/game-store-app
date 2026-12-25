using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public class CreateGameDto
{
    [Required]
    public string Name { get; set; }

    [Required(AllowEmptyStrings = false)]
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
    public Guid PublisherId { get; set; }

    [Required]
    public List<Guid> GenreIds { get; set; } = [];

    [Required]
    public List<Guid> PlatformIds { get; set; } = [];
}
