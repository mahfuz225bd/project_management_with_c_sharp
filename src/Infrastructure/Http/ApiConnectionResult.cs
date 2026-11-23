namespace ProjectManagement.Infrastructure.Http;

/// <summary>Result of a direct, unauthenticated API health request from the desktop client.</summary>
public sealed record ApiConnectionResult(bool IsReachable, string Message, Exception? Error = null);
