using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;

namespace GameStore.Requests;

public class CreatePlatformRequest
{
    [Required]
    public CreatePlatformDto Platform { get; set; } = null!;
}
