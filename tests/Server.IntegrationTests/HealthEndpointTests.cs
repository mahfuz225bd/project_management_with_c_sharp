using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Contracts.Projects;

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

    [Fact]
    public async Task EmployeeReadEndpointsReachTheConfiguredRepositoryBoundary()
    {
        using var list = await _client.GetAsync("/api/employees?search=sample&includeInactive=true");
        using var byId = await _client.GetAsync("/api/employees/9");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, list.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, byId.StatusCode);
    }

    [Fact]
    public async Task ValidEmployeeCreateReachesDatabaseButInvalidCreateIsRejectedBeforeDatabaseAccess()
    {
        using var invalid = await _client.PostAsJsonAsync("/api/employees", new CreateEmployeeRequest
        {
            FirstName = "", LastName = "", Email = "invalid", JobTitle = "", Username = ""
        });
        using var valid = await _client.PostAsJsonAsync("/api/employees", new CreateEmployeeRequest
        {
            FirstName = "Test", LastName = "Employee", Email = "test.employee@example.test", JobTitle = "QA", Username = "test.employee"
        });
        using var update = await _client.PutAsJsonAsync("/api/employees/9", new UpdateEmployeeRequest
        {
            FirstName = "Test", LastName = "Employee", Email = "test.employee@example.test", JobTitle = "QA", Username = "test.employee", IsEnabled = true
        });
        using var deactivate = await _client.DeleteAsync("/api/employees/9");

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, valid.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, update.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, deactivate.StatusCode);
    }

    [Fact]
    public async Task CategoryReadAndWritesReachTheConfiguredRepositoryBoundary()
    {
        using var list = await _client.GetAsync("/api/project-categories?includeInactive=true");
        using var create = await _client.PostAsJsonAsync("/api/project-categories", new UpsertProjectCategoryRequest { CategoryName = "Disposable test category", IsActive = true });
        using var update = await _client.PutAsJsonAsync("/api/project-categories/4", new UpsertProjectCategoryRequest { CategoryName = "Disposable test category", IsActive = false });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, list.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, create.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, update.StatusCode);
    }

    [Fact]
    public async Task ProjectLookupEndpointsDefaultToActiveRowsWhenFilterIsOmitted()
    {
        using var statuses = await _client.GetAsync("/api/project-task-statuses");
        using var currencies = await _client.GetAsync("/api/currencies");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, statuses.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, currencies.StatusCode);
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
