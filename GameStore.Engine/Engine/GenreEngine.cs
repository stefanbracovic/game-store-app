using System.ComponentModel.DataAnnotations;
using GameStore.Engine.DTO;
using GameStore.Engine.Engine.Outbox;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository;
using GameStore.Repository.Entities;
using GameStore.Repository.Interfaces;

namespace GameStore.Engine.Engine;

public class GenreEngine(
    IGenreRepository genreRepository,
    IGameRepository gameRepository,
    IOutboxWriter outboxWriter,
    GameStoreDbContext dbContext) : IGenreEngine
{
    private readonly IGenreRepository _genreRepository = genreRepository;
    private readonly IGameRepository _gameRepository = gameRepository;
    private readonly IOutboxWriter _outboxWriter = outboxWriter;
    private readonly GameStoreDbContext _dbContext = dbContext;

    public async Task<GenreDto?> GetByIdAsync(Guid id)
    {
        var genre = await _genreRepository.GetByIdAsync(id);
        return genre is null ? null : Map(genre);
    }

    public async Task<List<GenreDto>> GetAllGenresAsync()
    {
        var genres = await _genreRepository.GetAllGenresAsync();
        return [.. genres.Select(Map)];
    }

    public async Task<GenreDto> CreateAsync(CreateGenreDto dto)
    {
        await ValidateAsync(null, dto.Name, dto.ParentGenreId);

        var now = DateTime.UtcNow;

        var created = new Genre
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            ParentGenreId = dto.ParentGenreId,
            Version = 1,
        };

        await _genreRepository.AddAsync(created);

        var genreCreatedEvent = new GenreCreatedEvent
        {
            EventId = Guid.NewGuid(),
            GenreId = created.Id,
            Name = created.Name,
            ParentGenreId = created.ParentGenreId,
            CreatedAtUtc = now,
            Version = created.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.GenreCreated,
            created.Id,
            "Genre",
            created.Version,
            genreCreatedEvent);

        await _dbContext.SaveChangesAsync();

        return Map(created);
    }

    public async Task<GenreDto> UpdateGenreAsync(UpdateGenreDto dto)
    {
        var genre = await _genreRepository.GetByIdAsync(dto.Id)
            ?? throw new NotFoundException($"Genre {dto.Id} not found.");

        Guid? parentId = null;
        if (!string.IsNullOrWhiteSpace(dto.ParentGenreId) &&
            Guid.TryParse(dto.ParentGenreId, out var parsed))
        {
            parentId = parsed;
        }

        await ValidateAsync(dto.Id, dto.Name, parentId);

        genre.Name = dto.Name;
        genre.ParentGenreId = parentId;
        genre.Version++;

        await _genreRepository.UpdateAsync(genre);

        var genreUpdatedEvent = new GenreUpdatedEvent
        {
            EventId = Guid.NewGuid(),
            GenreId = genre.Id,
            Name = genre.Name,
            ParentGenreId = genre.ParentGenreId,
            UpdatedAtUtc = DateTime.UtcNow,
            Version = genre.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.GenreUpdated,
            genre.Id,
            "Genre",
            genre.Version,
            genreUpdatedEvent);

        await _dbContext.SaveChangesAsync();

        return Map(genre);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var genre = await _genreRepository.GetByIdAsync(id) ?? throw new NotFoundException($"Genre {id} not found.");
        var hasChildren = await _genreRepository.GetByParentIdAsync(id);
        if (hasChildren.Any())
        {
            throw new ConflictException("Genre cannot be deleted because it has child genres.");
        }

        genre.Version++;

        var genreDeletedEvent = new GenreDeletedEvent
        {
            EventId = Guid.NewGuid(),
            GenreId = genre.Id,
            DeletedAtUtc = DateTime.UtcNow,
            Version = genre.Version,
        };

        await _outboxWriter.AddAsync(
            OutboxEventTypes.GenreDeleted,
            genre.Id,
            "Genre",
            genre.Version,
            genreDeletedEvent);

        var deleted = await _genreRepository.DeleteAsync(id);
        await _dbContext.SaveChangesAsync();

        return deleted;
    }

    public async Task<List<GenreDto>> GetByParentIdAsync(Guid parentId)
    {
        var genres = await _genreRepository.GetByParentIdAsync(parentId);
        return [.. genres.Select(Map)];
    }

    public async Task<List<GameDto>> GetGamesByGenreIdAsync(Guid id)
    {
        var games = await _gameRepository.GetGamesByGenreIdAsync(id);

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

    private async Task ValidateAsync(Guid? genreId, string name, Guid? parentGenreId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Genre name is required.");
        }

        if (!parentGenreId.HasValue)
        {
            return;
        }

        if (parentGenreId == genreId)
        {
            throw new ValidationException("Cyclic reference is not allowed.");
        }

        var parent = await _genreRepository.GetByIdAsync(parentGenreId.Value)
            ?? throw new ValidationException("Parent genre does not exist.");

        if (genreId.HasValue && await HasCycle(genreId.Value, parent.Id))
        {
            throw new ValidationException("Cyclic reference detected.");
        }
    }

    private async Task<bool> HasCycle(Guid genreId, Guid parentGenreId)
    {
        var current = parentGenreId;

        while (true)
        {
            var parent = await _genreRepository.GetByIdAsync(current);

            if (parent is null || !parent.ParentGenreId.HasValue)
            {
                return false;
            }

            if (parent.Id == genreId)
            {
                return true;
            }

            current = parent.ParentGenreId.Value;
        }
    }

    private static GenreDto Map(Genre g) => new()
    {
        Id = g.Id,
        Name = g.Name,
        ParentGenreId = g.ParentGenreId,
    };
}