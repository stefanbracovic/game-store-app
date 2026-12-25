using Bogus;
using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Seed;

public class BigDataSeeder(GameStoreDbContext context)
{
    private const int BatchSize = 2_000;
    private const int PublisherCount = 50;

    private static readonly string[] GenreNames =
    [
        "Strategy", "RPG", "Sports", "Races", "Action", "Adventure",
        "Puzzle & Skill", "Simulation", "Horror", "Platformer",
    ];

    private static readonly (string Name, string Parent)[] SubGenres =
    [
        ("RTS", "Strategy"), ("TBS", "Strategy"), ("Rally", "Races"),
        ("Arcade", "Races"), ("FPS", "Action"), ("TPS", "Action"),
    ];

    private static readonly string[] PlatformTypes =
        ["Mobile", "Browser", "Desktop", "Console", "PlayStation 5", "Xbox Series X", "Nintendo Switch"];

    private static readonly string[] Adjectives =
    [
        "Dark", "Lost", "Eternal", "Silent", "Crimson", "Frozen", "Hidden", "Broken", "Golden",
        "Savage", "Cosmic", "Forgotten", "Rising", "Final", "Wild", "Neon", "Shattered", "Ancient",
    ];

    private static readonly string[] Nouns =
    [
        "Kingdom", "Legacy", "Horizon", "Empire", "Odyssey", "Legends", "Frontier", "Chronicles",
        "Warriors", "Realm", "Quest", "Arena", "Voyage", "Fortress", "Echoes", "Rebellion", "Galaxy",
    ];

    private readonly GameStoreDbContext _context = context;

    public async Task SeedAsync(int targetCount = 100_000, CancellationToken ct = default)
    {
        var existing = await _context.Game.CountAsync(ct);
        if (existing >= targetCount)
        {
            return;
        }

        var refs = new ReferenceIds(
            await EnsureGenresAsync(ct),
            await EnsurePlatformsAsync(ct),
            await EnsurePublishersAsync(ct));

        var toCreate = targetCount - existing;
        var faker = new Faker();

        _context.ChangeTracker.AutoDetectChangesEnabled = false;

        for (var created = 0; created < toCreate; created += BatchSize)
        {
            var size = Math.Min(BatchSize, toCreate - created);
            var batch = BuildBatch(faker, refs, existing + created, size);

            _context.Game.AddRange(batch.Games);
            _context.GameGenre.AddRange(batch.GenreLinks);
            _context.GamePlatform.AddRange(batch.PlatformLinks);
            _context.Comments.AddRange(batch.Comments);

            await _context.SaveChangesAsync(ct);
            _context.ChangeTracker.Clear();
        }

        _context.ChangeTracker.AutoDetectChangesEnabled = true;
    }

    private static SeedBatch BuildBatch(Faker f, ReferenceIds refs, int startIndex, int size)
    {
        var batch = new SeedBatch();

        for (var i = 0; i < size; i++)
        {
            var game = CreateGame(f, refs.PublisherIds, startIndex + i);

            batch.Games.Add(game);
            batch.GenreLinks.AddRange(PickIds(f, refs.GenreIds)
                .Select(id => new GameGenre { GameId = game.Id, GenreId = id }));
            batch.PlatformLinks.AddRange(PickIds(f, refs.PlatformIds)
                .Select(id => new GamePlatform { GameId = game.Id, PlatformId = id }));
            batch.Comments.AddRange(CreateComments(f, game));
        }

        return batch;
    }

    private static Game CreateGame(Faker f, List<Guid> publisherIds, int index)
    {
        var name = $"{f.PickRandom(Adjectives)} {f.PickRandom(Nouns)} {f.Random.Int(1, 99)}";
        var suffix = f.Random.Hexadecimal(4, string.Empty).ToLowerInvariant();

        return new Game
        {
            Id = Guid.NewGuid(),
            Name = name,
            Key = $"{Slugify(name)}-{index}-{suffix}",
            Description = f.Lorem.Paragraph(2),
            Price = Math.Round(f.Random.Decimal(0.99m, 99.99m), 2),
            UnitInStock = f.Random.Int(0, 500),
            Discount = f.PickRandom(0, 0, 0, 5, 10, 15, 20, 25, 30, 50),
            CreatedAt = f.Date.Past(5, DateTime.UtcNow),
            ViewsCount = f.Random.Int(0, 50_000),
            Version = 1,
            IsDeleted = false,
            PublisherId = f.PickRandom(publisherIds),
        };
    }

    private static IEnumerable<Guid> PickIds(Faker f, List<Guid> ids)
        => f.PickRandom(ids, f.Random.Int(1, 3)).Distinct();

    private static IEnumerable<Comment> CreateComments(Faker f, Game game)
        => f.Random.Int(1, 10) != 1
            ? []
            : Enumerable.Range(0, f.Random.Int(1, 3)).Select(_ => new Comment
            {
                Id = Guid.NewGuid(),
                GameId = game.Id,
                Name = f.Internet.UserName(),
                Body = f.Lorem.Sentences(2),
                IsDeleted = false,
                CreatedAtUtc = f.Date.Between(game.CreatedAt, DateTime.UtcNow),
                Version = 1,
            });

    private static string Slugify(string value)
        => string.Concat(value.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-')).Trim('-');

    private async Task<List<Guid>> EnsureGenresAsync(CancellationToken ct)
    {
        var existingNames = (await _context.Genre.Select(g => g.Name).ToListAsync(ct)).ToHashSet();

        var toAdd = GenreNames
            .Where(n => !existingNames.Contains(n))
            .Select(n => new Genre { Id = Guid.NewGuid(), Name = n, Version = 1 });
        _context.Genre.AddRange(toAdd);
        await _context.SaveChangesAsync(ct);

        var byName = await _context.Genre.AsNoTracking().ToDictionaryAsync(g => g.Name, g => g.Id, ct);
        var subs = SubGenres
            .Where(s => !byName.ContainsKey(s.Name) && byName.ContainsKey(s.Parent))
            .Select(s => new Genre
            {
                Id = Guid.NewGuid(),
                Name = s.Name,
                ParentGenreId = byName[s.Parent],
                Version = 1,
            });
        _context.Genre.AddRange(subs);
        await _context.SaveChangesAsync(ct);
        _context.ChangeTracker.Clear();

        return await _context.Genre.AsNoTracking().Select(g => g.Id).ToListAsync(ct);
    }

    private async Task<List<Guid>> EnsurePlatformsAsync(CancellationToken ct)
    {
        var existingTypes = (await _context.Platform.Select(p => p.Type).ToListAsync(ct)).ToHashSet();

        _context.Platform.AddRange(PlatformTypes
            .Where(t => !existingTypes.Contains(t))
            .Select(t => new Platform { Id = Guid.NewGuid(), Type = t, Version = 1 }));
        await _context.SaveChangesAsync(ct);
        _context.ChangeTracker.Clear();

        return await _context.Platform.AsNoTracking().Select(p => p.Id).ToListAsync(ct);
    }

    private async Task<List<Guid>> EnsurePublishersAsync(CancellationToken ct)
    {
        var missing = PublisherCount - await _context.Publisher.CountAsync(ct);

        if (missing > 0)
        {
            var f = new Faker();
            _context.Publisher.AddRange(Enumerable.Range(0, missing).Select(_ => new Publisher
            {
                Id = Guid.NewGuid(),
                CompanyName = $"{f.Company.CompanyName()} {Guid.NewGuid().ToString("N")[..4]}",
                HomePage = f.Internet.Url(),
                Description = f.Company.CatchPhrase(),
                Version = 1,
            }));
            await _context.SaveChangesAsync(ct);
            _context.ChangeTracker.Clear();
        }

        return await _context.Publisher.AsNoTracking().Select(p => p.Id).ToListAsync(ct);
    }

    private sealed record ReferenceIds(
        List<Guid> GenreIds,
        List<Guid> PlatformIds,
        List<Guid> PublisherIds);

    private sealed class SeedBatch
    {
        public List<Game> Games { get; } = [];

        public List<GameGenre> GenreLinks { get; } = [];

        public List<GamePlatform> PlatformLinks { get; } = [];

        public List<Comment> Comments { get; } = [];
    }
}