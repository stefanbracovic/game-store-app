namespace GameStore.Repository.Entities;

public class CommentBan
{
    public Guid Id { get; set; }

    public string UserName { get; set; } = null!;

    public string Duration { get; set; } = null!;

    public DateTime? ExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}