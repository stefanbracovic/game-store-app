using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IGenreEngine
{
    Task<GenreDto?> GetByIdAsync(Guid id);

    Task<List<GenreDto>> GetAllGenresAsync();

    Task<GenreDto> CreateAsync(CreateGenreDto dto);

    Task<bool> DeleteAsync(Guid id);

    Task<GenreDto> UpdateGenreAsync(UpdateGenreDto dto);

    Task<List<GenreDto>> GetByParentIdAsync(Guid parentId);

    Task<List<GameDto>> GetGamesByGenreIdAsync(Guid id);
}