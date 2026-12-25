using System.ComponentModel.DataAnnotations;

namespace GameStore.Requests;

public class CommentContentRequest
{
    [Required]
    public string Name { get; set; } = null!;

    [Required]
    public string Body { get; set; } = null!;
}