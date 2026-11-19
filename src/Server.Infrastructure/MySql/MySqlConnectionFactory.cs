using MySqlConnector;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Creates short-lived server-side MySQL connections; the desktop never receives this configuration.</summary>
public sealed class MySqlConnectionFactory(MySqlOptions options)
{
    public async Task<MySqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
            throw new InvalidOperationException("Central database configuration is missing.");

        var connection = new MySqlConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
