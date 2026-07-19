using Microsoft.EntityFrameworkCore;
using Returno.Modules.Catalog.Domain;
using System.Reflection.Emit;

namespace Returno.Modules.Catalog.Infrastructure;

public sealed class CatalogDbContext : DbContext
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ChatMessageEntity> ChatMessages => Set<ChatMessageEntity>();
    public DbSet<UserStatsEntity> UserStats => Set<UserStatsEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();

    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Automatycznie ładuje wszystkie konfiguracje (w tym ItemConfiguration) z tego projektu
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
