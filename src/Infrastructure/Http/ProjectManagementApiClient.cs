using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Contracts.Synchronization;

namespace ProjectManagement.Infrastructure.Http;

/// <summary>Typed desktop HTTP client. It never receives or uses a MySQL connection string.</summary>
public sealed class ProjectManagementApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public Uri? BaseAddress => httpClient.BaseAddress;

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync("health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    /// <summary>Sends a real unauthenticated health request and retains transport failure details for diagnostics.</summary>
    public async Task<ApiConnectionResult> CheckConnectionAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync("health", cancellationToken);
            var address = GetSafeApiOrigin(httpClient.BaseAddress);
            return response.IsSuccessStatusCode
                ? new ApiConnectionResult(true, $"API reachable at {address} (HTTP {(int)response.StatusCode}).")
                : new ApiConnectionResult(false, $"API at {address} responded with HTTP {(int)response.StatusCode}.");
        }
        catch (HttpRequestException exception)
        {
            return new ApiConnectionResult(false,
                $"Cannot reach API at {GetSafeApiOrigin(httpClient.BaseAddress)}: {ApiTransportFailure.Describe(exception)}",
                exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            return new ApiConnectionResult(false,
                $"Cannot reach API at {GetSafeApiOrigin(httpClient.BaseAddress)}: {ApiTransportFailure.Describe(exception)}",
                exception);
        }
    }

    public async Task<PagedResponse<ProjectListItemResponse>> GetProjectsAsync(string? search, bool includeArchived, CancellationToken cancellationToken) =>
        await GetAsync<PagedResponse<ProjectListItemResponse>>($"api/projects?page=1&pageSize=100&includeArchived={includeArchived}&search={Uri.EscapeDataString(search ?? string.Empty)}", cancellationToken);

    public Task<PagedResponse<ProjectListItemResponse>> GetProjectsPageAsync(int page, int pageSize, string? search, bool includeArchived, CancellationToken cancellationToken, IReadOnlyList<ListFilterCondition>? filters = null, string filterLogic = "AND") =>
        GetAsync<PagedResponse<ProjectListItemResponse>>($"api/projects?page={page}&pageSize={pageSize}&includeArchived={includeArchived}&search={Uri.EscapeDataString(search ?? string.Empty)}&filterLogic={filterLogic}&filters={Uri.EscapeDataString(JsonSerializer.Serialize(filters ?? []))}", cancellationToken);

    public Task<ProjectResponse> GetProjectAsync(int projectId, CancellationToken cancellationToken) => GetAsync<ProjectResponse>($"api/projects/{projectId}", cancellationToken);
    public Task<ProjectResponse> CreateProjectAsync(CreateProjectRequest request, CancellationToken cancellationToken) => SendAsync<ProjectResponse>(HttpMethod.Post, "api/projects", request, cancellationToken);
    public Task<ProjectResponse> UpdateProjectAsync(int projectId, UpdateProjectRequest request, CancellationToken cancellationToken) => SendAsync<ProjectResponse>(HttpMethod.Put, $"api/projects/{projectId}", request, cancellationToken);
    public Task<ProjectResponse> ArchiveProjectAsync(int projectId, long recordVersion, CancellationToken cancellationToken) => SendAsync<ProjectResponse>(HttpMethod.Post, $"api/projects/{projectId}/archive?recordVersion={recordVersion}", null, cancellationToken);
    public Task<ProjectResponse> RestoreProjectAsync(int projectId, long recordVersion, CancellationToken cancellationToken) => SendAsync<ProjectResponse>(HttpMethod.Post, $"api/projects/{projectId}/restore?recordVersion={recordVersion}", null, cancellationToken);
    public Task DeleteProjectAsync(int projectId, long recordVersion, CancellationToken cancellationToken) => SendAsync(HttpMethod.Delete, $"api/projects/{projectId}?recordVersion={recordVersion}", null, cancellationToken);

    public Task<IReadOnlyList<TaskListItemResponse>> GetProjectTasksAsync(int projectId, bool includeArchived, CancellationToken cancellationToken) => GetAsync<IReadOnlyList<TaskListItemResponse>>($"api/tasks/project/{projectId}?includeArchived={includeArchived}", cancellationToken);
    public Task<PagedResponse<TaskListItemResponse>> GetTasksPageAsync(int page, int pageSize, string? search, int? projectId, bool includeArchived, CancellationToken cancellationToken, IReadOnlyList<ListFilterCondition>? filters = null, string filterLogic = "AND") =>
        GetAsync<PagedResponse<TaskListItemResponse>>($"api/tasks?page={page}&pageSize={pageSize}&search={Uri.EscapeDataString(search ?? string.Empty)}&projectId={projectId}&includeArchived={includeArchived}&filterLogic={filterLogic}&filters={Uri.EscapeDataString(JsonSerializer.Serialize(filters ?? []))}", cancellationToken);
    public Task<TaskResponse> GetTaskAsync(int taskId, CancellationToken cancellationToken) => GetAsync<TaskResponse>($"api/tasks/{taskId}", cancellationToken);
    public Task<TaskResponse> CreateTaskAsync(CreateTaskRequest request, CancellationToken cancellationToken) => SendAsync<TaskResponse>(HttpMethod.Post, "api/tasks", request, cancellationToken);
    public Task<TaskResponse> UpdateTaskAsync(int taskId, UpdateTaskRequest request, CancellationToken cancellationToken) => SendAsync<TaskResponse>(HttpMethod.Put, $"api/tasks/{taskId}", request, cancellationToken);
    public Task<TaskResponse> UpdateTaskStatusAsync(int taskId, UpdateTaskStatusRequest request, CancellationToken cancellationToken) => SendAsync<TaskResponse>(HttpMethod.Patch, $"api/tasks/{taskId}/status", request, cancellationToken);
    public Task<TaskResponse> ArchiveTaskAsync(int taskId, long recordVersion, CancellationToken cancellationToken) => SendAsync<TaskResponse>(HttpMethod.Post, $"api/tasks/{taskId}/archive?recordVersion={recordVersion}", null, cancellationToken);
    public Task<TaskResponse> RestoreTaskAsync(int taskId, long recordVersion, CancellationToken cancellationToken) => SendAsync<TaskResponse>(HttpMethod.Post, $"api/tasks/{taskId}/restore?recordVersion={recordVersion}", null, cancellationToken);
    public Task DeleteTaskAsync(int taskId, long recordVersion, CancellationToken cancellationToken) => SendAsync(HttpMethod.Delete, $"api/tasks/{taskId}?recordVersion={recordVersion}", null, cancellationToken);

    public Task<IReadOnlyList<EmployeeResponse>> GetActiveEmployeesAsync(CancellationToken cancellationToken) => GetAsync<IReadOnlyList<EmployeeResponse>>("api/employees/active", cancellationToken);
    public Task<IReadOnlyList<EmployeeResponse>> GetEmployeesAsync(string? search, bool includeInactive, CancellationToken cancellationToken) => GetAsync<IReadOnlyList<EmployeeResponse>>($"api/employees?includeInactive={includeInactive}&search={Uri.EscapeDataString(search ?? string.Empty)}", cancellationToken);
    public Task<EmployeeResponse> GetEmployeeAsync(int employeeId, CancellationToken cancellationToken) => GetAsync<EmployeeResponse>($"api/employees/{employeeId}", cancellationToken);
    public Task<EmployeeResponse> CreateEmployeeAsync(CreateEmployeeRequest request, CancellationToken cancellationToken) => SendAsync<EmployeeResponse>(HttpMethod.Post, "api/employees", request, cancellationToken);
    public Task<EmployeeResponse> UpdateEmployeeAsync(int employeeId, UpdateEmployeeRequest request, CancellationToken cancellationToken) => SendAsync<EmployeeResponse>(HttpMethod.Put, $"api/employees/{employeeId}", request, cancellationToken);
    public Task DeactivateEmployeeAsync(int employeeId, CancellationToken cancellationToken) => SendAsync(HttpMethod.Delete, $"api/employees/{employeeId}", null, cancellationToken);
    public Task<IReadOnlyList<ProjectCategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken) => GetCategoriesAsync(includeInactive: false, cancellationToken);
    public Task<IReadOnlyList<ProjectCategoryResponse>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken) => GetAsync<IReadOnlyList<ProjectCategoryResponse>>($"api/project-categories?includeInactive={includeInactive}", cancellationToken);
    public Task<ProjectCategoryResponse> CreateCategoryAsync(UpsertProjectCategoryRequest request, CancellationToken cancellationToken) => SendAsync<ProjectCategoryResponse>(HttpMethod.Post, "api/project-categories", request, cancellationToken);
    public Task<ProjectCategoryResponse> UpdateCategoryAsync(int categoryId, UpsertProjectCategoryRequest request, CancellationToken cancellationToken) => SendAsync<ProjectCategoryResponse>(HttpMethod.Put, $"api/project-categories/{categoryId}", request, cancellationToken);
    public Task<IReadOnlyList<ProjectTaskStatusResponse>> GetStatusesAsync(CancellationToken cancellationToken) => GetAsync<IReadOnlyList<ProjectTaskStatusResponse>>("api/project-task-statuses?includeInactive=false", cancellationToken);
    public Task<IReadOnlyList<ProjectTaskStatusResponse>> GetStatusesAsync(bool includeInactive, CancellationToken cancellationToken) => GetAsync<IReadOnlyList<ProjectTaskStatusResponse>>($"api/project-task-statuses?includeInactive={includeInactive}", cancellationToken);
    public Task<ProjectTaskStatusResponse> CreateStatusAsync(UpsertProjectTaskStatusRequest request, CancellationToken cancellationToken) => SendAsync<ProjectTaskStatusResponse>(HttpMethod.Post, "api/project-task-statuses", request, cancellationToken);
    public Task<ProjectTaskStatusResponse> UpdateStatusAsync(int statusId, UpsertProjectTaskStatusRequest request, CancellationToken cancellationToken) => SendAsync<ProjectTaskStatusResponse>(HttpMethod.Put, $"api/project-task-statuses/{statusId}", request, cancellationToken);
    public Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(CancellationToken cancellationToken) => GetAsync<IReadOnlyList<CurrencyResponse>>("api/currencies?includeInactive=false", cancellationToken);
    public Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(bool includeInactive, CancellationToken cancellationToken) => GetAsync<IReadOnlyList<CurrencyResponse>>($"api/currencies?includeInactive={includeInactive}", cancellationToken);
    public Task<CurrencyResponse> UpsertCurrencyAsync(UpsertCurrencyRequest request, CancellationToken cancellationToken) => SendAsync<CurrencyResponse>(HttpMethod.Put, $"api/currencies/{Uri.EscapeDataString(request.CurrencyCode)}", request, cancellationToken);
    public Task<IReadOnlyList<ProjectPriorityResponse>> GetPrioritiesAsync(bool includeInactive, CancellationToken cancellationToken) => GetAsync<IReadOnlyList<ProjectPriorityResponse>>($"api/project-priorities?includeInactive={includeInactive}", cancellationToken);
    public Task<ProjectPriorityResponse> UpdatePriorityAsync(int priorityId, UpdateProjectPriorityRequest request, CancellationToken cancellationToken) => SendAsync<ProjectPriorityResponse>(HttpMethod.Put, $"api/project-priorities/{priorityId}", request, cancellationToken);
    public Task<SyncTaskStatusResponse> SynchronizeTaskStatusAsync(SyncTaskStatusRequest request, CancellationToken cancellationToken) => SendAsync<SyncTaskStatusResponse>(HttpMethod.Post, "api/sync/task-status", request, cancellationToken);

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken) => await SendAsync<T>(HttpMethod.Get, path, null, cancellationToken);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? payload, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, path, payload, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        return result ?? throw new ApiException((int)response.StatusCode, "The API returned an empty response.");
    }

    private async Task SendAsync(HttpMethod method, string path, object? payload, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, path, payload, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string path, object? payload, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (payload is not null)
            request.Content = JsonContent.Create(payload, options: JsonOptions);
        var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return response;
        var message = await ReadProblemAsync(response, cancellationToken);
        response.Dispose();
        throw new ApiException((int)response.StatusCode, message);
    }

    private static async Task<string> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var root = document.RootElement;
            var title = ReadString(root, "title");
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = new List<string>();
                foreach (var field in errors.EnumerateObject())
                {
                    var fieldMessages = field.Value.ValueKind == JsonValueKind.Array
                        ? field.Value.EnumerateArray().Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString()).Where(value => !string.IsNullOrWhiteSpace(value))
                        : field.Value.ValueKind == JsonValueKind.String ? [field.Value.GetString()] : [];
                    foreach (var message in fieldMessages)
                        messages.Add($"{field.Name}: {message}");
                }
                if (messages.Count > 0)
                    return Truncate(string.Join(Environment.NewLine, messages));
            }

            var detail = ReadString(root, "detail");
            return Truncate(string.IsNullOrWhiteSpace(detail) ? title ?? "The API request failed." : detail);
        }
        catch (JsonException)
        {
            return "The API request failed.";
        }
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private static string GetSafeApiOrigin(Uri? address)
    {
        if (address is null)
            return "the configured address";

        var safeAddress = new UriBuilder(address) { UserName = string.Empty, Password = string.Empty };
        return safeAddress.Uri.GetLeftPart(UriPartial.Authority);
    }

    private static string Truncate(string message) => message.Length <= 1000 ? message : message[..1000];
}
