using System.ComponentModel.DataAnnotations;

namespace GameStore.Requests;

public class AddCommentRequest
{
    [Required]
    public CommentContentRequest Comment { get; set; } = default!;

    public string? ParentId { get; set; }

    public string? Action { get; set; }
}