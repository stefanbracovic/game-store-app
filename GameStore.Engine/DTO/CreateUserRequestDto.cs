namespace GameStore.Engine.DTO;

public class CreateUserRequestDto
{
    public CreateUserModelDto User { get; set; } = new();

    public List<Guid> Roles { get; set; } = [];

    public string Password { get; set; } = string.Empty;

    public string ConfirmPassword { get; set; } = string.Empty;
}