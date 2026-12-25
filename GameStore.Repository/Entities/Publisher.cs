using System.ComponentModel.DataAnnotations;

namespace GameStore.Repository.Entities;

public class Publisher
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    public string HomePage { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public long Version { get; set; }

    public ICollection<Game> Games { get; set; } = [];
}