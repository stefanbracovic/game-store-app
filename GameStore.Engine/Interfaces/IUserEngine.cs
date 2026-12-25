using GameStore.Engine.DTO;
using GameStore.Engine.DTO.Auth;

namespace GameStore.Engine.Interfaces;

public interface IUserEngine
{
    Task<List<UserDto>> GetUsersAsync();

    Task<UserDto?> GetUserByIdAsync(Guid id);

    Task CreateUserAsync(CreateUserRequestDto request);

    Task UpdateUserAsync(UpdateUserRequestDto request);

    Task DeleteUserAsync(Guid id);

    Task<List<RoleDto>> GetUserRolesAsync(Guid id);

    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);

    Task<AccessResponseDto> CheckAccessAsync(Guid userId, AccessRequestDto request);
}