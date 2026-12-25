using System.ComponentModel.DataAnnotations;

namespace GameStore.Engine.DTO;

public sealed class UpdateCommentRequest
{
    [Required]
    public string Body { get; set; } = string.Empty;
}