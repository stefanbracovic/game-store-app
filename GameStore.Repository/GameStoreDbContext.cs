using GameStore.Repository.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository;

public class GameStoreDbContext(DbContextOptions<GameStoreDbContext> options)
    : DbContext(options)
{
    public DbSet<Game> Game { get; set; }

    public DbSet<Genre> Genre { get; set; }

    public DbSet<Platform> Platform { get; set; }

    public DbSet<Publisher> Publisher { get; set; }

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderGame> OrderGames => Set<OrderGame>();

    public DbSet<GameGenre> GameGenre { get; set; }

    public DbSet<GamePlatform> GamePlatform { get; set; }

    public DbSet<Comment> Comments => Set<Comment>();

    public DbSet<CommentBan> CommentBans => Set<CommentBan>();

    public DbSet<OutboxMessage> OutboxMessages { get; set; }

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<User> Users { get; set; } = null!;

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<GameGenre>(entity =>
        {
            entity.HasKey(e => new { e.GameId, e.GenreId });

            entity.HasOne(e => e.Game)
                .WithMany(g => g.GameGenres)
                .HasForeignKey(e => e.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Genre)
                .WithMany(g => g.GameGenres)
                .HasForeignKey(e => e.GenreId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GamePlatform>(entity =>
        {
            entity.HasKey(e => new { e.GameId, e.PlatformId });

            entity.HasOne(e => e.Game)
                .WithMany(g => g.GamePlatforms)
                .HasForeignKey(e => e.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Platform)
                .WithMany(p => p.GamePlatforms)
                .HasForeignKey(e => e.PlatformId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Genre>(entity =>
        {
            entity.Property(g => g.Name)
                .IsRequired();

            entity.HasIndex(g => g.Name)
                .IsUnique();

            entity.HasOne(g => g.ParentGenre)
                .WithMany(g => g.SubGenres)
                .HasForeignKey(g => g.ParentGenreId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Game>(entity =>
        {
            entity.Property(g => g.Name).IsRequired();
            entity.Property(g => g.Key).IsRequired();
            entity.HasIndex(g => g.Key).IsUnique();

            entity.Property(g => g.Version)
                .IsRequired();

            entity.Property(g => g.Price)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.Property(g => g.UnitInStock).IsRequired();

            entity.Property(g => g.Discount)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.Property(g => g.PublisherId).IsRequired();
        });

        modelBuilder.Entity<Platform>(entity =>
        {
            entity.Property(p => p.Type).IsRequired();

            entity.HasIndex(p => p.Type).IsUnique();
        });

        modelBuilder.Entity<Publisher>().ToTable("Publisher");

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Id).ValueGeneratedOnAdd();
            entity.Property(o => o.CustomerId).IsRequired();
            entity.Property(o => o.Status)
                .IsRequired()
                .HasConversion<string>();
            entity.Property(o => o.Date).IsRequired(false);
        });

        modelBuilder.Entity<OrderGame>(entity =>
        {
            entity.HasKey(og => og.Id);

            entity.Property(og => og.Id)
                .ValueGeneratedNever();

            entity.HasIndex(og => new { og.OrderId, og.ProductId })
                .IsUnique();

            entity.Property(og => og.Price)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.Property(og => og.Quantity).IsRequired();

            entity.Property(og => og.Discount)
                .IsRequired(false)
                .HasPrecision(18, 2);

            entity.HasOne(og => og.Order)
                .WithMany(o => o.OrderGames)
                .HasForeignKey(og => og.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Name)
                .IsRequired();

            entity.Property(c => c.Body)
                .IsRequired();

            entity.Property(c => c.IsDeleted)
                .IsRequired();

            entity.Property(c => c.Action)
                .HasConversion<string>()
                .IsRequired(false);

            entity.Property(c => c.CreatedAtUtc)
                .IsRequired();

            entity.HasOne(c => c.Game)
                .WithMany(g => g.Comments)
                .HasForeignKey(c => c.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.ParentComment)
                .WithMany(c => c.ChildComments)
                .HasForeignKey(c => c.ParentCommentId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(c => c.QuotedComment)
                .WithMany()
                .HasForeignKey(c => c.QuotedCommentId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(c => c.GameId);
            entity.HasIndex(c => c.ParentCommentId);
            entity.HasIndex(c => c.QuotedCommentId);
        });

        modelBuilder.Entity<CommentBan>(entity =>
        {
            entity.HasKey(b => b.Id);

            entity.Property(b => b.UserName)
                .IsRequired();

            entity.Property(b => b.Duration)
                .IsRequired();

            entity.Property(b => b.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(b => b.UserName);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.EventType)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.AggregateType)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Payload)
                .IsRequired();

            entity.Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(x => x.Error)
                .HasMaxLength(4000);

            entity.Property(x => x.OccurredAtUtc)
                .IsRequired();

            entity.HasIndex(x => new { x.Status, x.OccurredAtUtc });

            entity.HasIndex(x => new { x.AggregateType, x.AggregateId, x.Version });
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id)
                .ValueGeneratedNever();

            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(u => u.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.IsDeleted)
                .IsRequired();

            entity.HasIndex(u => u.Email)
                .IsUnique();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasIndex(r => r.Name)
                .IsUnique();
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(rp => rp.Id);

            entity.Property(rp => rp.Permission)
                .HasConversion<string>()
                .IsRequired();

            entity.HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(ur => ur.Id);

            entity.HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(ur => new { ur.UserId, ur.RoleId })
                .IsUnique();
        });
    }
}