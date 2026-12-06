using ProviderOptimizer.Application;
using ProviderOptimizer.Domain;
using Xunit;

namespace ProviderOptimizer.UnitTests;

/// <summary>
/// Pruebas unitarias
/// </summary>
public sealed class OptimizationServiceTests
{
    // Punto de la solicitud (centro de Bogotá) usado en la mayoría de pruebas.
    private const double ReqLat = 4.64, ReqLon = -74.07;

    [Fact]
    public async Task SelectsEligibleProviderAndReturnsRankedCandidates()
    {
        var providers = new List<Provider> {
            new(Guid.NewGuid(), "Grúas Norte", ["grua"], true, true, 4.61, -74.08, 4.8, 3),
            new(Guid.NewGuid(), "Asistencia Centro", ["bateria", "grua"], true, true, 4.65, -74.06, 4.2, 2)
        };
        var repo = new FakeRepository(providers);
        var service = new OptimizationService(repo);

        var result = await service.OptimizeAsync(new OptimizeRequest("grua", ReqLat, ReqLon), CancellationToken.None);

        Assert.NotNull(result.SelectedProvider);
        Assert.Equal(2, result.Candidates.Count);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task SelectedProviderIsTheFirstCandidateWithHighestScore()
    {
        var repo = new FakeRepository(new List<Provider> {
            new(Guid.NewGuid(), "A", ["grua"], true, true, 4.61, -74.08, 4.8, 3),
            new(Guid.NewGuid(), "B", ["grua"], true, true, 4.90, -74.00, 3.0, 1)
        });

        var result = await new OptimizationService(repo)
            .OptimizeAsync(new OptimizeRequest("grua", ReqLat, ReqLon), CancellationToken.None);

        Assert.Equal(result.Candidates[0].Id, result.SelectedProvider.Id);
        Assert.True(result.Candidates[0].Score >= result.Candidates[1].Score);
    }

    [Fact]
    public async Task PrefersTheClosestProviderWhenRatingAndCapacityAreEqual()
    {
        var near = new Provider(Guid.NewGuid(), "Cercano", ["grua"], true, true, 4.65, -74.07, 4.5, 2);
        var far = new Provider(Guid.NewGuid(), "Lejano", ["grua"], true, true, 4.90, -74.07, 4.5, 2);
        var service = new OptimizationService(new FakeRepository(new List<Provider> { far, near }));

        var result = await service.OptimizeAsync(new OptimizeRequest("grua", ReqLat, ReqLon), CancellationToken.None);

        Assert.Equal(near.Id, result.SelectedProvider.Id);
        Assert.True(result.SelectedProvider.DistanceKm < result.Candidates[1].DistanceKm);
    }

    [Fact]
    public async Task ExcludesProvidersThatDoNotOfferTheRequestedService()
    {
        var repo = new FakeRepository(new List<Provider> {
            new(Guid.NewGuid(), "Solo batería", ["bateria"], true, true, 4.64, -74.07, 5, 5),
            new(Guid.NewGuid(), "Grúa", ["grua"], true, true, 4.80, -74.07, 3, 1)
        });

        var result = await new OptimizationService(repo)
            .OptimizeAsync(new OptimizeRequest("GRUA", ReqLat, ReqLon), CancellationToken.None); // mayúsculas a propósito

        Assert.Single(result.Candidates);
        Assert.Equal("Grúa", result.SelectedProvider.Name);
    }

    [Fact]
    public async Task ReservesCapacityOfTheSelectedProvider()
    {
        var provider = new Provider(Guid.NewGuid(), "Unico", ["grua"], true, true, 4.64, -74.07, 4.5, 2);
        var service = new OptimizationService(new FakeRepository(new List<Provider> { provider }));

        await service.OptimizeAsync(new OptimizeRequest("grua", ReqLat, ReqLon), CancellationToken.None);

        Assert.Equal(1, provider.Capacity);
        Assert.Equal(1, provider.Version);
    }

    [Fact]
    public async Task ThrowsInvalidOperationWhenNoProviderIsEligible()
    {
        var service = new OptimizationService(new FakeRepository(new List<Provider>()));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.OptimizeAsync(new OptimizeRequest("grua", ReqLat, ReqLon), CancellationToken.None));
    }

    [Fact]
    public async Task RejectsInvalidCoordinates()
    {
        var service = new OptimizationService(new FakeRepository(new List<Provider>()));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.OptimizeAsync(new OptimizeRequest("grua", 120, 0), CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RejectsEmptyAssistanceType(string type)
    {
        var service = new OptimizationService(new FakeRepository(new List<Provider>()));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.OptimizeAsync(new OptimizeRequest(type, ReqLat, ReqLon), CancellationToken.None));
    }

    private sealed class FakeRepository(List<Provider> providers) : IProviderRepository
    {
        public int Saves { get; private set; }

        public Task<IReadOnlyList<Provider>> GetAvailableAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Provider>>(providers);

        public Task<Provider?> GetByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(providers.FirstOrDefault(x => x.Id == id));

        public Task SaveChangesAsync(CancellationToken ct) { Saves++; return Task.CompletedTask; }

        public Task AddAsync(Provider provider, CancellationToken ct) { providers.Add(provider); return Task.CompletedTask; }
    }
}
