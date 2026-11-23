namespace ProjectManagement.Infrastructure.Http;

/// <summary>Safe API failure exposed to desktop view models without server internals.</summary>
public sealed class ApiException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
