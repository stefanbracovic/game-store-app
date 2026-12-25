using GameStore.Engine.DTO;
using GameStore.Engine.DTO.Auth;

namespace GameStore.Engine.Interfaces;

public interface IAuthMicroserviceClient
{
    Task<AuthServiceLoginResponseDto> LoginAsync(AuthServiceLoginRequestDto request);

    Task<List<AuthServiceUserDto>> GetUsersAsync();

    Task<AuthServiceUserDto?> GetUserByIdAsync(Guid id);

    Task CreateUserAsync(CreateUserDto request);

    Task UpdateUserAsync(UpdateUserRequestDto request);

    Task DeleteUserAsync(Guid id);
}