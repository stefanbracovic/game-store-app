using GameStore.Engine.DTO;
using GameStore.Engine.Engine.Outbox;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;

namespace GameStore.Engine.Engine;

public class PublisherEngine(
    IPublisherRepository publisherRepository,
    IGameRepository gameRepository,
    IOutboxWriter outboxWriter,
    GameStoreDbContext dbContext) : IPublisherEngine
{
    private readonly IPublisherRepository _publisherRepository = publisherRepository;
    private readonly IGameRepository _gameRepository = gameRepository;
    private readonly IOutboxWriter _outboxWriter = outboxWriter;
    private readonly GameStoreDbContext _dbContext = dbContext;

    public async Task<PublisherDto> CreatePublisherAsync(CreatePublisherDto input)
    {
        if (string.IsNullOrWhiteSpace(input.CompanyName) ||
            string.IsNullOrWhiteSpace(input.HomePage) ||
            string.IsNullOrWhiteSpace(input.Description))
        {
            throw new ValidationDomainException("All fields are mandatory.");
        }

        var existing = await _publisherRepository.GetByCompanyNameAsync(input.CompanyName);
        if (existing is not null)
        {
            throw new ConflictException("Publisher with the same company name already exists.");
        }

        var now = DateTime.UtcNow;

        var publisher = new Publisher
        {
            Id = Guid.NewGuid(),
            CompanyName = input.CompanyName,
            HomePage = input.HomePage,
            Description = input.Description,
            Version = 1,
        };

        await _publisherRepository.AddAsync(publisher);

        var publisherCreatedEvent = new PublisherCreatedEvent
        {
            EventId = Guid.NewGuid(),
            PublisherId = publisher.Id,
            CompanyName = publisher.CompanyName,
            HomePage = publisher.HomePage,
            Description = publisher.Description,
            CreatedAtUtc = now,
            Version = publisher.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.PublisherCreated,
            publisher.Id,
            "Publisher",
            publisher.Version,
            publisherCreatedEvent);

        await _dbContext.SaveChangesAsync();

        return MapToDto(publisher);
    }

    public async Task<PublisherDto?> GetPublisherByIdAsync(Guid id)
    {
        var publisher = await _publisherRepository.GetByIdAsync(id);
        return publisher is null ? null : MapToDto(publisher);
    }

    public async Task<PublisherDto?> GetPublisherByCompanyNameAsync(string companyName)
    {
        var publisher = await _publisherRepository.GetByCompanyNameAsync(companyName);
        return publisher is null ? null : MapToDto(publisher);
    }

    public async Task<List<PublisherDto>> GetAllPublisherAsync()
    {
        var publishers = await _publisherRepository.GetAllAsync();
        return [.. publishers.Select(MapToDto)];
    }

    public async Task<PublisherDto?> GetPublisherByGameKeyAsync(string key)
    {
        var publisher = await _publisherRepository.GetPublisherByGameKeyAsync(key);
        return publisher is null ? null : MapToDto(publisher);
    }

    public async Task<PublisherDto?> UpdatePublisherAsync(UpdatePublisherDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.CompanyName) ||
            string.IsNullOrWhiteSpace(dto.HomePage) ||
            string.IsNullOrWhiteSpace(dto.Description))
        {
            throw new ValidationDomainException("All fields are mandatory.");
        }

        var existing = await _publisherRepository.GetByCompanyNameAsync(dto.CompanyName);
        if (existing is not null && existing.Id != dto.Id)
        {
            throw new ConflictException("Publisher with the same company name already exists.");
        }

        var publisher = await _publisherRepository.GetByIdAsync(dto.Id)
            ?? throw new NotFoundException("Publisher not found.");

        publisher.CompanyName = dto.CompanyName;
        publisher.HomePage = dto.HomePage;
        publisher.Description = dto.Description;
        publisher.Version++;

        await _publisherRepository.UpdateAsync(publisher);

        var publisherUpdatedEvent = new PublisherUpdatedEvent
        {
            EventId = Guid.NewGuid(),
            PublisherId = publisher.Id,
            CompanyName = publisher.CompanyName,
            HomePage = publisher.HomePage,
            Description = publisher.Description,
            UpdatedAtUtc = DateTime.UtcNow,
            Version = publisher.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.PublisherUpdated,
            publisher.Id,
            "Publisher",
            publisher.Version,
            publisherUpdatedEvent);

        await _dbContext.SaveChangesAsync();

        return MapToDto(publisher);
    }

    public async Task<bool> DeletePublisherAsync(Guid id)
    {
        var publisher = await _publisherRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Publisher not found.");

        var hasGames = await _gameRepository.HasGamesForPublisherAsync(id);
        if (hasGames)
        {
            throw new ConflictException("Publisher cannot be deleted because it has associated games.");
        }

        publisher.Version++;

        var publisherDeletedEvent = new PublisherDeletedEvent
        {
            EventId = Guid.NewGuid(),
            PublisherId = publisher.Id,
            DeletedAtUtc = DateTime.UtcNow,
            Version = publisher.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.PublisherDeleted,
            publisher.Id,
            "Publisher",
            publisher.Version,
            publisherDeletedEvent);

        await _publisherRepository.DeleteAsync(publisher.Id);
        await _dbContext.SaveChangesAsync();

        return true;
    }

    public async Task<List<GameDto>> GetGamesByPublisherNameAsync(string companyName)
    {
        var publisher = await _publisherRepository.GetByCompanyNameAsync(companyName);
        if (publisher is null)
        {
            return [];
        }

        var games = await _publisherRepository.GetGamesByPublisherNameAsync(companyName);

        return
        [
            .. games.Select(g => new GameDto
            {
                Id = g.Id,
                Name = g.Name,
                Key = g.Key,
                Description = g.Description,
                Price = g.Price,
                Discount = g.Discount,
                UnitInStock = g.UnitInStock,
                PublisherId = g.PublisherId,
            })
        ];
    }

    private static PublisherDto MapToDto(Publisher publisher) => new()
    {
        Id = publisher.Id,
        CompanyName = publisher.CompanyName,
        HomePage = publisher.HomePage,
        Description = publisher.Description,
    };
}