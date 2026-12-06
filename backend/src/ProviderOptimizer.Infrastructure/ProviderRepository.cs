using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProviderOptimizer.Application;
using ProviderOptimizer.Domain;

namespace ProviderOptimizer.Infrastructure;

public sealed class ProviderRepository(ProviderDbContext db) : IProviderRepository
{
    private const int SqlUniqueConstraintViolation = 2627;
    private const int SqlUniqueIndexViolation = 2601;

    public async Task<IReadOnlyList<Provider>> GetAvailableAsync(CancellationToken ct) =>
        await db.Providers.AsNoTracking()
            .Where(p => p.IsActive && p.IsAvailable && p.Capacity > 0)
            .ToListAsync(ct);

    public Task<Provider?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Providers.SingleOrDefaultAsync(p => p.Id == id, ct);

    public async Task SaveChangesAsync(CancellationToken ct) => await db.SaveChangesAsync(ct);

     public async Task AddAsync(Provider provider, CancellationToken ct)
    {
        var assistanceJson = JsonSerializer.Serialize(provider.AssistanceTypes);

        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC dbo.usp_Provider_Insert @Id={provider.Id}, @Name={provider.Name}, @AssistanceTypesJson={assistanceJson}, @IsActive={provider.IsActive}, @IsAvailable={provider.IsAvailable}, @Latitude={provider.Latitude}, @Longitude={provider.Longitude}, @Rating={provider.Rating}, @Capacity={provider.Capacity}",
                ct);
        }
        catch (SqlException ex) when (ex.Number is SqlUniqueConstraintViolation or SqlUniqueIndexViolation)
        {
            throw new DuplicateProviderException(provider.Id);
        }
    }
}
