using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ProviderOptimizer.IntegrationTests;

/// <summary>
/// Pruebas de integración de la API en memoria
/// </summary>
public sealed class ApiEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiEndpointTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    [Fact]
    public async Task HealthReturnsUp()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("UP", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OptimizeWithInvalidLatitudeReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/optimize",
            new { assistanceType = "grua", latitude = 120, longitude = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateProviderWithBlankNameReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/providers", new
        {
            name = "",
            assistanceTypes = new[] { "grua" },
            isActive = true,
            isAvailable = true,
            latitude = 4.6,
            longitude = -74.0,
            rating = 4.0,
            capacity = 1
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
