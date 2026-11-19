namespace ProjectManagement.Infrastructure.Http;

/// <summary>HTTPS API endpoint configuration for the desktop client.</summary>
public sealed class ApiClientOptions
{
    public const string SectionName = "Api";
    public string BaseAddress { get; set; } = "https://localhost:7051";
}
