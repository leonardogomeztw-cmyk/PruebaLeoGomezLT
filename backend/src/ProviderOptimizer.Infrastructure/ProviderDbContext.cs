using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProviderOptimizer.Domain;

namespace ProviderOptimizer.Infrastructure;

public sealed class ProviderDbContext(DbContextOptions<ProviderDbContext> options) : DbContext(options)
{
    public DbSet<Provider> Providers => Set<Provider>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var jsonConverter = new ValueConverter<string[], string>(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<string[]>(value, (JsonSerializerOptions?)null) ?? Array.Empty<string>());
        var jsonComparer = new ValueComparer<string[]>(
            (left, right) => left != null && right != null && left.SequenceEqual(right),
            value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            value => value.ToArray());

        var entity = modelBuilder.Entity<Provider>();
        entity.ToTable("Providers", "dbo");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("Id").ValueGeneratedNever();
        entity.Property(x => x.Name).HasColumnName("Name").HasMaxLength(160).IsRequired();

        var assistance = entity.Property(x => x.AssistanceTypes).HasColumnName("AssistanceTypesJson")
            .HasColumnType("nvarchar(max)").HasConversion(jsonConverter).IsRequired();
        assistance.Metadata.SetValueComparer(jsonComparer);

        entity.Property(x => x.IsActive).HasColumnName("IsActive");
        entity.Property(x => x.IsAvailable).HasColumnName("IsAvailable");
        entity.Property(x => x.Latitude).HasColumnName("Latitude");
        entity.Property(x => x.Longitude).HasColumnName("Longitude");
        entity.Property(x => x.Rating).HasColumnName("Rating");
        entity.Property(x => x.Capacity).HasColumnName("Capacity");
        entity.Property(x => x.Version).HasColumnName("Version").IsConcurrencyToken();
    }
}
