using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IPublisherEngine
{
    Task<PublisherDto> CreatePublisherAsync(CreatePublisherDto input);

    Task<PublisherDto?> GetPublisherByIdAsync(Guid id);

    Task<PublisherDto?> GetPublisherByCompanyNameAsync(string companyName);

    Task<List<PublisherDto>> GetAllPublisherAsync();

    Task<PublisherDto?> GetPublisherByGameKeyAsync(string key);

    Task<PublisherDto?> UpdatePublisherAsync(UpdatePublisherDto dto);

    Task<bool> DeletePublisherAsync(Guid id);

    Task<List<GameDto>> GetGamesByPublisherNameAsync(string companyName);
}
