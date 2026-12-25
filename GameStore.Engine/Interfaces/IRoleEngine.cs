using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IRoleEngine
{
    Task<List<RoleDto>> GetAllAsync();

    Task<RoleDto?> GetByIdAsync(Guid id);

    Task<RoleDto> CreateAsync(CreateRoleRequestDto dto);

    Task<RoleDto> UpdateAsync(UpdateRoleRequestDto dto);

    Task DeleteAsync(Guid id);

    Task<List<string>> GetPermissionsAsync();

    Task<List<string>> GetPermissionsByRoleIdAsync(Guid roleId);
}