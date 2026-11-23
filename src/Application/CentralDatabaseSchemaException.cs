namespace ProjectManagement.Application;

/// <summary>Raised when the configured MySQL database is reachable but lacks required application migrations.</summary>
public sealed class CentralDatabaseSchemaException : Exception
{
    public CentralDatabaseSchemaException(Exception innerException) : base("The central database schema is missing required application tables or columns.", innerException) { }
}
