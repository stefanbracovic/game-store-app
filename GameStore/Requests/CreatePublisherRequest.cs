using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;

namespace GameStore.Requests;

public class CreatePublisherRequest
{
    [Required]
    public CreatePublisherDto Publisher { get; set; } = null!;
}
