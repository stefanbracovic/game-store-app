namespace GameStore.Engine.DTO.Auth;

public class LoginModelDto
{
    public string Login { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public bool InternalAuth { get; set; }
}