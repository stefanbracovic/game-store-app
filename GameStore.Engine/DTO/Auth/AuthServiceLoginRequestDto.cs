namespace GameStore.Engine.DTO.Auth;

public class AuthServiceLoginRequestDto
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}