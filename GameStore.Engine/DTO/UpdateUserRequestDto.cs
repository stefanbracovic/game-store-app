namespace GameStore.Engine.DTO;

public class UpdateUserRequestDto
{
    public UpdateUserModelDto User { get; set; } = new();

    public List<Guid> Roles { get; set; } = [];

    public string Password { get; set; } = string.Empty;
}