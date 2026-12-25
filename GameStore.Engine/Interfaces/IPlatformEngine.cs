using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IPlatformEngine
{
    Task<PlatformDto?> GetByIdAsync(Guid id);

    Task<List<PlatformDto>> GetAllPlatformsAsync();

    Task<PlatformDto> CreateAsync(CreatePlatformDto dto);

    Task<PlatformDto?> UpdatePlatformAsync(UpdatePlatformDto dto);

    Task<bool> DeleteAsync(Guid id);

    Task<bool> PlatformExistsAsync(Guid id);
}
