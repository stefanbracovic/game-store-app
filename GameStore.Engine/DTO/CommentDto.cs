namespace GameStore.Engine.DTO;

public class CommentDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string Body { get; set; } = null!;

    public List<CommentDto> ChildComments { get; set; } = [];

    public Guid? ParentId { get; internal set; }

    public bool IsDeleted { get; set; }
}