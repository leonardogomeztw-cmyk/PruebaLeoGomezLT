using ProviderOptimizer.Domain;

namespace ProviderOptimizer.Application;

//  Contratos
public sealed record OptimizeRequest(string AssistanceType, double Latitude, double Longitude);

public sealed record ProviderDto(Guid Id, string Name, double EtaMinutes, double DistanceKm, double Rating, int Capacity, double Score);

public sealed record OptimizeResult(Guid RequestId, ProviderDto SelectedProvider, IReadOnlyList<ProviderDto> Candidates);

public sealed record AvailableProviderDto(
    Guid Id, string Name, string[] AssistanceTypes, double Latitude, double Longitude, double Rating, int Capacity);

public sealed class DuplicateProviderException(Guid id)
    : Exception($"Ya existe un proveedor con el identificador {id}.");

public interface IProviderRepository
{
     Task<IReadOnlyList<Provider>> GetAvailableAsync(CancellationToken ct);

    Task<Provider?> GetByIdAsync(Guid id, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    Task AddAsync(Provider provider, CancellationToken ct);
}

public interface IOptimizationService
{
    Task<OptimizeResult> OptimizeAsync(OptimizeRequest request, CancellationToken ct);
}
