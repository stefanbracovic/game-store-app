namespace GameStore.Engine.DTO;

public class UpdateRoleRequestDto
{
    public UpdateRoleModelDto Role { get; set; } = new();

    public List<string> Permissions { get; set; } = [];
}