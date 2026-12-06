using ProviderOptimizer.Domain;

namespace ProviderOptimizer.Application;

public sealed class OptimizationService(IProviderRepository repository) : IOptimizationService
{
    private const double EtaWeight = .40, DistanceWeight = .30, RatingWeight = .20, CapacityWeight = .10;
    private const double AverageSpeedKmH = 30d;
    private const double MinEtaMinutes = 3d;

    public async Task<OptimizeResult> OptimizeAsync(OptimizeRequest request, CancellationToken ct)
    {
        Validate(request);

        var providers = await repository.GetAvailableAsync(ct);

        var eligible = providers
            .Where(p => p.IsActive && p.IsAvailable && p.Capacity > 0 && p.Supports(request.AssistanceType))
            .ToList();

        if (eligible.Count == 0)
            throw new InvalidOperationException("No eligible providers were found.");

        var measured = eligible.Select(p =>
        {
            var distance = HaversineKm(request.Latitude, request.Longitude, p.Latitude, p.Longitude);
            var eta = Math.Max(MinEtaMinutes, distance / AverageSpeedKmH * 60d);
            return new { Provider = p, Distance = distance, Eta = eta };
        }).ToList();

         var maxDistance = Math.Max(1, measured.Max(x => x.Distance));
        var maxEta = Math.Max(1, measured.Max(x => x.Eta));
        var maxCapacity = Math.Max(1, measured.Max(x => x.Provider.Capacity));
        
        var ranking = measured.Select(x =>
        {
            var score = (1 - x.Eta / maxEta) * EtaWeight
                      + (1 - x.Distance / maxDistance) * DistanceWeight
                      + (x.Provider.Rating / 5d) * RatingWeight
                      + (x.Provider.Capacity / (double)maxCapacity) * CapacityWeight;

            return new ProviderDto(x.Provider.Id, x.Provider.Name, Math.Round(x.Eta, 1),
                Math.Round(x.Distance, 2), x.Provider.Rating, x.Provider.Capacity, Math.Round(score, 4));
        }).OrderByDescending(x => x.Score).ToList();

        var winner = ranking[0];
        var selected = await repository.GetByIdAsync(winner.Id, ct)
            ?? throw new InvalidOperationException("Selected provider could not be reloaded.");

        selected.Reserve();
        await repository.SaveChangesAsync(ct);

        return new OptimizeResult(Guid.NewGuid(), winner, ranking);
    }

    private static void Validate(OptimizeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.AssistanceType))
            throw new ArgumentException("AssistanceType is required.");
        if (request.Latitude is < -90 or > 90)
            throw new ArgumentException("Latitude must be between -90 and 90.");
        if (request.Longitude is < -180 or > 180)
            throw new ArgumentException("Longitude must be between -180 and 180.");
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
