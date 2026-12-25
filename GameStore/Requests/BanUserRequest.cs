using System.ComponentModel.DataAnnotations;

namespace GameStore.Requests;

public class BanUserRequest
{
    [Required]
    public string User { get; set; } = null!;

    [Required]
    public string Duration { get; set; } = null!;
}