using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine.Outbox;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;

namespace GameStore.Engine.Engine;

public class PlatformEngine(
    IPlatformRepository platformRepository,
    IOutboxWriter outboxWriter,
    GameStoreDbContext dbContext) : IPlatformEngine
{
    private readonly IPlatformRepository _platformRepository = platformRepository;
    private readonly IOutboxWriter _outboxWriter = outboxWriter;
    private readonly GameStoreDbContext _dbContext = dbContext;

    public async Task<PlatformDto?> GetByIdAsync(Guid id)
    {
        var platform = await _platformRepository.GetByIdAsync(id);
        return platform is null
            ? null
            : new PlatformDto
            {
                Id = platform.Id,
                Type = platform.Type,
            };
    }

    public async Task<List<PlatformDto>> GetAllPlatformsAsync()
    {
        var platforms = await _platformRepository.GetAllPlatformsAsync();

        return
        [
            .. platforms.Select(p => new PlatformDto
            {
                Id = p.Id,
                Type = p.Type,
            })
        ];
    }

    public async Task<PlatformDto> CreateAsync(CreatePlatformDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Type))
        {
            throw new ValidationException("Platform type is required.");
        }

        var exists = await _platformRepository.ExistsByTypeAsync(dto.Type);
        if (exists)
        {
            throw new ConflictException($"Platform {dto.Type} already exists.");
        }

        var now = DateTime.UtcNow;

        var platform = new Platform
        {
            Id = Guid.NewGuid(),
            Type = dto.Type,
            Version = 1,
        };

        await _platformRepository.AddAsync(platform);

        var platformCreatedEvent = new PlatformCreatedEvent
        {
            EventId = Guid.NewGuid(),
            PlatformId = platform.Id,
            Type = platform.Type,
            CreatedAtUtc = now,
            Version = platform.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.PlatformCreated,
            platform.Id,
            "Platform",
            platform.Version,
            platformCreatedEvent);

        await _dbContext.SaveChangesAsync();

        return new PlatformDto
        {
            Id = platform.Id,
            Type = platform.Type,
        };
    }

    public async Task<PlatformDto?> UpdatePlatformAsync(UpdatePlatformDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Type))
        {
            throw new ValidationException("Platform type is required.");
        }

        var platform = await _platformRepository.GetByIdAsync(dto.Id);
        if (platform is null)
        {
            return null;
        }

        var exists = await _platformRepository.ExistsByTypeAsync(dto.Type);
        if (exists && !string.Equals(platform.Type, dto.Type, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Platform {dto.Type} already exists.");
        }

        platform.Type = dto.Type;
        platform.Version++;

        await _platformRepository.UpdateAsync(platform);

        var platformUpdatedEvent = new PlatformUpdatedEvent
        {
            EventId = Guid.NewGuid(),
            PlatformId = platform.Id,
            Type = platform.Type,
            UpdatedAtUtc = DateTime.UtcNow,
            Version = platform.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.PlatformUpdated,
            platform.Id,
            "Platform",
            platform.Version,
            platformUpdatedEvent);

        await _dbContext.SaveChangesAsync();

        return new PlatformDto
        {
            Id = platform.Id,
            Type = platform.Type,
        };
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var platform = await _platformRepository.GetByIdAsync(id);
        if (platform is null)
        {
            return false;
        }

        platform.Version++;

        var platformDeletedEvent = new PlatformDeletedEvent
        {
            EventId = Guid.NewGuid(),
            PlatformId = platform.Id,
            DeletedAtUtc = DateTime.UtcNow,
            Version = platform.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.PlatformDeleted,
            platform.Id,
            "Platform",
            platform.Version,
            platformDeletedEvent);

        var deleted = await _platformRepository.DeleteByIdAsync(id);
        await _dbContext.SaveChangesAsync();

        return deleted;
    }

    public async Task<bool> PlatformExistsAsync(Guid id)
    {
        return await _platformRepository.PlatformExistsAsync(id);
    }
}