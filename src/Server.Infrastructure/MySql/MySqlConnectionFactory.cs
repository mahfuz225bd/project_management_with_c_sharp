using MySqlConnector;
using Microsoft.Extensions.Logging;
using ProjectManagement.Application;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Creates short-lived server-side MySQL connections; the desktop never receives this configuration.</summary>
public sealed partial class MySqlConnectionFactory(MySqlOptions options, ILogger<MySqlConnectionFactory> logger)
{
    public async Task<MySqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            MissingConnectionString(logger, "MySql:ConnectionString");
            throw new CentralDatabaseUnavailableException();
        }

        ConfigurationDetected(logger, "MySql:ConnectionString");

        var connection = new MySqlConnection(options.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            ConnectionOpened(logger);
            return connection;
        }
        catch (MySqlException exception)
        {
            await connection.DisposeAsync();
            ConnectionFailed(logger, exception.Number, exception.SqlState);
            throw new CentralDatabaseUnavailableException(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Required configuration setting {Setting} is missing.")]
    private static partial void MissingConnectionString(ILogger logger, string setting);

    [LoggerMessage(Level = LogLevel.Information, Message = "Required database setting {Setting} is configured; its value is intentionally not logged.")]
    private static partial void ConfigurationDetected(ILogger logger, string setting);

    [LoggerMessage(Level = LogLevel.Information, Message = "Central MySQL connection opened successfully.")]
    private static partial void ConnectionOpened(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "MySQL connection failed with provider error {ErrorNumber} and SQL state {SqlState}. Verify MySql:ConnectionString host, port, database, and account; credentials are not logged.")]
    private static partial void ConnectionFailed(ILogger logger, int errorNumber, string? sqlState);
}
