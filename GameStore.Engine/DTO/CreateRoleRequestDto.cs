namespace GameStore.Engine.DTO;

public class CreateRoleRequestDto
{
    public RoleCreatePayloadDto Role { get; set; } = new();

    public List<string> Permissions { get; set; } = [];
}