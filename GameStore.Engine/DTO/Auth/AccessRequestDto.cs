namespace GameStore.Engine.DTO.Auth;

public class AccessRequestDto
{
    public string TargetPage { get; set; } = string.Empty;

    public string? TargetId { get; set; }
}