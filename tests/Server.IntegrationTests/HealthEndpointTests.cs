using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Server.IntegrationTests;

public sealed class HealthEndpointTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(TestApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task HealthEndpointReportsProcessHealthWithoutClaimingDatabaseHealth()
    {
        using var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"ok\"", payload, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProjectApiDoesNotRequireLogin()
    {
        using var response = await _client.GetAsync("/api/projects?page=1&pageSize=25&includeArchived=false");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("central database", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MyProfileRouteIsRemovedWithoutAnAuthenticatedUser()
    {
        using var response = await _client.GetAsync("/api/employees/me");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ReadinessReportsMissingDatabaseConfigurationAsServiceUnavailable()
    {
        using var response = await _client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("connection string", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoginRouteIsRemoved()
    {
        using var response = await _client.GetAsync("/api/auth/sign-in");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("MySql:ConnectionString", string.Empty);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["MySql:ConnectionString"] = string.Empty }));
    }
}
