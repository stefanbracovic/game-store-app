using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface IPublisherRepository
{
    Task<Publisher?> GetByIdAsync(Guid id);

    Task<Publisher?> GetByCompanyNameAsync(string companyName);

    Task<IEnumerable<Publisher>> GetAllAsync();

    Task AddAsync(Publisher publisher);

    Task UpdateAsync(Publisher publisher);

    Task DeleteAsync(Guid id);

    Task<Publisher?> GetPublisherByGameKeyAsync(string key);

    Task<List<Game>> GetGamesByPublisherNameAsync(string companyName);
}
