using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface IGenreRepository
{
    Task<Genre?> GetByIdAsync(Guid id);

    Task<IEnumerable<Genre>> GetAllGenresAsync();

    Task AddAsync(Genre genre);

    Task<bool> DeleteAsync(Guid id);

    Task UpdateAsync(Genre genre);

    Task<IEnumerable<Genre>> GetByParentIdAsync(Guid parentId);
}
