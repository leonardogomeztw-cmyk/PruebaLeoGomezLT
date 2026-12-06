using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    public HealthEndpointTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();
    [Fact]
    public async Task HealthReturnsUp()
    {
        var response = await _client.GetAsync("/health");
        Assert.True(response.IsSuccessStatusCode);
    }
}
