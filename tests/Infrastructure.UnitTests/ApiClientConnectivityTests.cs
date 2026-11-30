using System.Net;
using System.Net.Sockets;
using System.Net.Http.Json;
using System.Text.Json;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Infrastructure.Http;

namespace Infrastructure.UnitTests;

public sealed class ApiClientConnectivityTests
{
    private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] ExpectedActiveProjectLookupPaths =
    [
        "/api/project-task-statuses?includeInactive=false",
        "/api/currencies?includeInactive=false"
    ];
    [Fact]
    public async Task HealthCheckDistinguishesConnectionRefusedFromHttpResponse()
    {
        var refusal = new HttpRequestException("Connection refused.", new SocketException((int)SocketError.ConnectionRefused));
        using var httpClient = new HttpClient(new StubHandler((_, _) => Task.FromException<HttpResponseMessage>(refusal)))
        {
            BaseAddress = new Uri("https://localhost:7051/")
        };
        var apiClient = new ProjectManagementApiClient(httpClient);

        var result = await apiClient.CheckConnectionAsync(CancellationToken.None);

        Assert.False(result.IsReachable);
        Assert.Contains("connection was refused", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Same(refusal, result.Error);
    }

    [Fact]
    public async Task EmployeeAndCategoryCrudMethodsUseExpectedApiRoutesAndVerbs()
    {
        var employee = new EmployeeResponse(7, "Eve", "Example", "eve@example.test", "Engineer", "100", "200", "300", "Address", "City", "Region", "ZIP", "Country", "Note", "eve", ProjectManagement.Contracts.Authentication.RoleName.Employee, true);
        var category = new ProjectCategoryResponse(4, "Research", true);
        var calls = new List<(HttpMethod Method, string Path)>();
        using var httpClient = new HttpClient(new StubHandler((request, _) =>
        {
            calls.Add((request.Method, request.RequestUri!.PathAndQuery));
            var payload = request.Method == HttpMethod.Delete ? string.Empty : request.RequestUri.AbsolutePath.Contains("employees", StringComparison.Ordinal)
                ? request.Method == HttpMethod.Get && !request.RequestUri.AbsolutePath.EndsWith("/7", StringComparison.Ordinal)
                    ? JsonSerializer.Serialize(new[] { employee }, WebJsonOptions)
                    : JsonSerializer.Serialize(employee, WebJsonOptions)
                : request.Method == HttpMethod.Get
                    ? JsonSerializer.Serialize(new[] { category }, WebJsonOptions)
                    : JsonSerializer.Serialize(category, WebJsonOptions);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = request.Method == HttpMethod.Delete ? new StringContent(string.Empty) : new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
            });
        })) { BaseAddress = new Uri("http://localhost:5206/") };
        var client = new ProjectManagementApiClient(httpClient);

        _ = await client.GetEmployeesAsync("eve", includeInactive: true, CancellationToken.None);
        _ = await client.GetEmployeeAsync(7, CancellationToken.None);
        _ = await client.CreateEmployeeAsync(new CreateEmployeeRequest { FirstName = "Eve", LastName = "Example", Email = "eve@example.test", JobTitle = "Engineer", Username = "eve" }, CancellationToken.None);
        _ = await client.UpdateEmployeeAsync(7, new UpdateEmployeeRequest { FirstName = "Eve", LastName = "Example", Email = "eve@example.test", JobTitle = "Engineer", Username = "eve" }, CancellationToken.None);
        _ = await client.UpdateEmployeeAsync(0, new UpdateEmployeeRequest { FirstName = "Admin", LastName = "User", Email = "admin@example.test", JobTitle = "Administrator", Username = "admin" }, CancellationToken.None);
        await client.DeactivateEmployeeAsync(7, CancellationToken.None);
        _ = await client.GetCategoriesAsync(includeInactive: true, CancellationToken.None);
        _ = await client.CreateCategoryAsync(new UpsertProjectCategoryRequest { CategoryName = "Research", IsActive = true }, CancellationToken.None);
        _ = await client.UpdateCategoryAsync(4, new UpsertProjectCategoryRequest { CategoryName = "Research", IsActive = true }, CancellationToken.None);

        Assert.Equal(new[]
        {
            (HttpMethod.Get, "/api/employees?includeInactive=True&search=eve"),
            (HttpMethod.Get, "/api/employees/7"),
            (HttpMethod.Post, "/api/employees"),
            (HttpMethod.Put, "/api/employees/7"),
            (HttpMethod.Put, "/api/employees/0"),
            (HttpMethod.Delete, "/api/employees/7"),
            (HttpMethod.Get, "/api/project-categories?includeInactive=True"),
            (HttpMethod.Post, "/api/project-categories"),
            (HttpMethod.Put, "/api/project-categories/4")
        }, calls);
    }

    [Fact]
    public async Task ProjectLookupRequestsExplicitlyAskForActiveRows()
    {
        var status = new ProjectTaskStatusResponse(2, "In Progress", 50m, true);
        var currency = new CurrencyResponse("USD", "US Dollar", true);
        var paths = new List<string>();
        using var httpClient = new HttpClient(new StubHandler((request, _) =>
        {
            paths.Add(request.RequestUri!.PathAndQuery);
            var payload = request.RequestUri.AbsolutePath.EndsWith("project-task-statuses", StringComparison.Ordinal)
                ? JsonSerializer.Serialize(new[] { status }, WebJsonOptions)
                : JsonSerializer.Serialize(new[] { currency }, WebJsonOptions);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
            });
        })) { BaseAddress = new Uri("http://localhost:5206/") };
        var client = new ProjectManagementApiClient(httpClient);

        var statuses = await client.GetStatusesAsync(CancellationToken.None);
        var currencies = await client.GetCurrenciesAsync(CancellationToken.None);

        Assert.Equal("In Progress", Assert.Single(statuses).StatusName);
        Assert.Equal("USD", Assert.Single(currencies).CurrencyCode);
        Assert.Equal(ExpectedActiveProjectLookupPaths, paths);
    }

    [Fact]
    public async Task PriorityConfigurationUsesStableListAndUpdateRoutes()
    {
        var priority = new ProjectPriorityResponse(1, "Low", true);
        var calls = new List<(HttpMethod Method, string Path)>();
        using var httpClient = new HttpClient(new StubHandler((request, _) =>
        {
            calls.Add((request.Method, request.RequestUri!.PathAndQuery));
            object payload = request.Method == HttpMethod.Get ? new[] { priority } : priority;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload, WebJsonOptions), System.Text.Encoding.UTF8, "application/json")
            });
        })) { BaseAddress = new Uri("http://localhost:5206/") };
        var client = new ProjectManagementApiClient(httpClient);

        Assert.Equal(priority, Assert.Single(await client.GetPrioritiesAsync(includeInactive: true, CancellationToken.None)));
        Assert.Equal(priority, await client.UpdatePriorityAsync(1, new UpdateProjectPriorityRequest { PriorityName = "Low", IsActive = true }, CancellationToken.None));

        Assert.Equal(new[]
        {
            (HttpMethod.Get, "/api/project-priorities?includeInactive=True"),
            (HttpMethod.Put, "/api/project-priorities/1")
        }, calls);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            sendAsync(request, cancellationToken);
    }
}
