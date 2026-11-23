namespace ProjectManagement.Infrastructure.Http;

/// <summary>HTTPS API endpoint configuration for the desktop client.</summary>
public sealed class ApiClientOptions
{
    public const string SectionName = "Api";
    /// <summary>
    /// Uses the matching HTTPS launch profile by default. Developers may override this
    /// with PROJECT_MANAGEMENT_API_URL without putting server or database secrets in the desktop app.
    /// </summary>
    public string BaseAddress { get; set; } = Environment.GetEnvironmentVariable("PROJECT_MANAGEMENT_API_URL") ?? "https://localhost:7051/";
}
