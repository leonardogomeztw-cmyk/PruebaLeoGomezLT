using ProviderOptimizer.Domain;
using Xunit;

namespace ProviderOptimizer.UnitTests;

/// <summary>Pruebas de las reglas de la entidad de dominio <see cref="Provider"/>.</summary>
public sealed class ProviderTests
{
    private static Provider Create(bool active = true, bool available = true, int capacity = 2) =>
        new(Guid.NewGuid(), "Proveedor", ["grua"], active, available, 4.6, -74.0, 4.0, capacity);

    [Fact]
    public void ReserveDecrementsCapacityAndIncrementsVersion()
    {
        var provider = Create(capacity: 2);

        provider.Reserve();

        Assert.Equal(1, provider.Capacity);
        Assert.Equal(1, provider.Version);
        Assert.True(provider.IsAvailable);
    }

    [Fact]
    public void ReserveMarksProviderUnavailableWhenCapacityReachesZero()
    {
        var provider = Create(capacity: 1);

        provider.Reserve();

        Assert.Equal(0, provider.Capacity);
        Assert.False(provider.IsAvailable);
    }

    [Theory]
    [InlineData(false, true, 1)]  // inactivo
    [InlineData(true, false, 1)]  // no disponible
    [InlineData(true, true, 0)]   // sin capacidad
    public void ReserveThrowsWhenProviderCannotServe(bool active, bool available, int capacity)
    {
        var provider = Create(active, available, capacity);

        Assert.Throws<InvalidOperationException>(provider.Reserve);
    }

    [Fact]
    public void SupportsIgnoresCase() => Assert.True(Create().Supports("GRUA"));

    [Fact]
    public void SupportsReturnsFalseForUnknownService() => Assert.False(Create().Supports("cerrajeria"));

    [Fact]
    public void ConstructorRejectsEmptyId() =>
        Assert.Throws<ArgumentException>(() =>
            new Provider(Guid.Empty, "X", ["grua"], true, true, 0, 0, 3, 1));

    [Fact]
    public void ConstructorRejectsBlankName() =>
        Assert.Throws<ArgumentException>(() =>
            new Provider(Guid.NewGuid(), " ", ["grua"], true, true, 0, 0, 3, 1));

    [Theory]
    [InlineData(91, 0, 3, 1)]     // latitud fuera de rango
    [InlineData(0, 181, 3, 1)]    // longitud fuera de rango
    [InlineData(0, 0, 5.1, 1)]    // rating fuera de rango
    [InlineData(0, 0, 3, -1)]     // capacidad negativa
    public void ConstructorRejectsOutOfRangeValues(double lat, double lon, double rating, int capacity) =>
        // ArgumentOutOfRangeException hereda de ArgumentException: la API lo traduce a HTTP 400.
        Assert.ThrowsAny<ArgumentException>(() =>
            new Provider(Guid.NewGuid(), "X", ["grua"], true, true, lat, lon, rating, capacity));
}
