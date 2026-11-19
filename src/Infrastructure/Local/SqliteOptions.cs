namespace ProjectManagement.Infrastructure.Local;

/// <summary>Configuration for the device-local SQLite file.</summary>
public sealed class SqliteOptions
{
    public const string SectionName = "LocalDatabase";
    public string Path { get; set; } = "project-management.local.sqlite";
}
