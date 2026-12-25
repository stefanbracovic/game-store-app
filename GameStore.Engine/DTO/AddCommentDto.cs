namespace GameStore.Engine.DTO;

public class AddCommentDto
{
    public string Name { get; set; } = null!;

    public string Body { get; set; } = null!;

    public Guid? ParentId { get; set; }

    public string? Action { get; set; }
}