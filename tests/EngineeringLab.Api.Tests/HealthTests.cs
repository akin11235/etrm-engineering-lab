using System.Net;
using System.Text.Json;

namespace EngineeringLab.Api.Tests;

[Collection("api")]
public class HealthTests(ApiFixture api)
{
    [Fact]
    public async Task Health_returns_ok()
    {
        var response = await api.Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ok", body.RootElement.GetProperty("status").GetString());
    }
}
