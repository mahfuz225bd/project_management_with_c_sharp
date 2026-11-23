namespace ProjectManagement.Application;

/// <summary>Safe exception used when the authoritative database is missing configuration or cannot be reached.</summary>
public sealed class CentralDatabaseUnavailableException : Exception
{
    public CentralDatabaseUnavailableException() : base("The central database is not configured or reachable.") { }
    public CentralDatabaseUnavailableException(Exception innerException) : base("The central database is not configured or reachable.", innerException) { }
}
