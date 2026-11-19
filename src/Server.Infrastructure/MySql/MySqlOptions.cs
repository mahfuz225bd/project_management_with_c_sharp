namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Central database configuration. The connection string must come from secret-managed configuration.</summary>
public sealed class MySqlOptions
{
    public const string SectionName = "MySql";
    public string ConnectionString { get; set; } = string.Empty;
}
