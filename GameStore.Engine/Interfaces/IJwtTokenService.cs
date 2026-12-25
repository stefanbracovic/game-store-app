using GameStore.Engine.DTO.Auth;

namespace GameStore.Engine.Interfaces;

public interface IJwtTokenService
{
    string GenerateToken(Guid userId, AuthServiceLoginResponseDto user);
}