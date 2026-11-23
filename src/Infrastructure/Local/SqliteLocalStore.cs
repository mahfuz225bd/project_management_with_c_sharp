using Microsoft.Data.Sqlite;
using System.Globalization;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Infrastructure.Local;

/// <summary>Minimal protected-data foundation: metadata and transactional outbox only.</summary>
public sealed partial class SqliteLocalStore(SqliteOptions options) : IOutboxStore
{
    private const string Schema = """
        PRAGMA journal_mode = WAL;
        PRAGMA foreign_keys = ON;
        CREATE TABLE IF NOT EXISTS outbox (
            operation_id TEXT PRIMARY KEY NOT NULL,
            operation_type TEXT NOT NULL,
            payload TEXT NOT NULL,
            created_at TEXT NOT NULL,
            retry_count INTEGER NOT NULL DEFAULT 0 CHECK (retry_count >= 0),
            last_error TEXT NULL,
            status TEXT NOT NULL DEFAULT 'pending'
                CHECK (status IN ('pending', 'processing', 'conflict', 'failed', 'acknowledged'))
        );
        CREATE TABLE IF NOT EXISTS project_cache (
            employee_id INTEGER NOT NULL,
            project_id INTEGER NOT NULL,
            project_name TEXT NOT NULL,
            manager_name TEXT NOT NULL,
            category_name TEXT NULL,
            priority INTEGER NOT NULL,
            priority_name TEXT NOT NULL,
            status_id INTEGER NOT NULL,
            status_name TEXT NOT NULL,
            completion_percentage REAL NOT NULL,
            currency_code TEXT NOT NULL,
            is_archived INTEGER NOT NULL,
            record_version INTEGER NOT NULL,
            cached_at TEXT NOT NULL,
            PRIMARY KEY (employee_id, project_id)
        );
        CREATE TABLE IF NOT EXISTS task_cache (
            employee_id INTEGER NOT NULL,
            task_id INTEGER NOT NULL,
            task_name TEXT NOT NULL,
            project_id INTEGER NOT NULL,
            assigned_employee_id INTEGER NOT NULL,
            assigned_employee_name TEXT NOT NULL,
            begin_date TEXT NULL,
            end_date TEXT NULL,
            cost_in_days REAL NULL,
            cost REAL NULL,
            currency_code TEXT NOT NULL,
            priority INTEGER NOT NULL,
            status_id INTEGER NOT NULL,
            status_name TEXT NOT NULL,
            completion_percentage REAL NOT NULL,
            is_archived INTEGER NOT NULL,
            record_version INTEGER NOT NULL,
            is_pending INTEGER NOT NULL DEFAULT 0,
            cached_at TEXT NOT NULL,
            PRIMARY KEY (employee_id, task_id)
        );
        CREATE INDEX IF NOT EXISTS ix_task_cache_employee_project ON task_cache(employee_id, project_id, is_archived);
        CREATE TABLE IF NOT EXISTS status_cache (
            employee_id INTEGER NOT NULL,
            status_id INTEGER NOT NULL,
            status_name TEXT NOT NULL,
            completion_percentage REAL NOT NULL,
            is_active INTEGER NOT NULL,
            cached_at TEXT NOT NULL,
            PRIMARY KEY (employee_id, status_id)
        );
        CREATE TABLE IF NOT EXISTS cache_metadata (
            key TEXT PRIMARY KEY NOT NULL,
            value TEXT NOT NULL
        );
        """;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = Schema;
        await command.ExecuteNonQueryAsync(cancellationToken);
        await EnsureColumnAsync(connection, "outbox", "employee_id", "INTEGER NULL", cancellationToken);
        await EnsureColumnAsync(connection, "outbox", "base_version", "INTEGER NULL", cancellationToken);
    }

    public async Task EnqueueAsync(SyncOperation operation, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO outbox (operation_id, operation_type, payload, created_at, retry_count, last_error, status)
            VALUES ($id, $type, $payload, $created, 0, NULL, 'pending');
            """;
        command.Parameters.AddWithValue("$id", operation.OperationId.ToString("D"));
        command.Parameters.AddWithValue("$type", operation.OperationType);
        command.Parameters.AddWithValue("$payload", operation.Payload);
        command.Parameters.AddWithValue("$created", operation.CreatedAt.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SyncOperation>> GetPendingAsync(int maximum, CancellationToken cancellationToken)
    {
        if (maximum is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(maximum), "Maximum must be between 1 and 500.");

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT operation_id, operation_type, payload, created_at, retry_count, last_error, status
            FROM outbox
            WHERE status IN ('pending', 'failed')
            ORDER BY created_at
            LIMIT $maximum;
            """;
        command.Parameters.AddWithValue("$maximum", maximum);
        var results = new List<SyncOperation>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new SyncOperation(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                DateTimeOffset.Parse(reader.GetString(3), CultureInfo.InvariantCulture),
                reader.GetInt32(4),
                Enum.Parse<SyncOperationStatus>(reader.GetString(6), ignoreCase: true),
                reader.IsDBNull(5) ? null : reader.GetString(5)));
        }

        return results;
    }

    public Task MarkProcessingAsync(Guid operationId, CancellationToken cancellationToken) =>
        UpdateStatusAsync(operationId, "processing", null, incrementRetry: false, cancellationToken);

    public Task MarkAcknowledgedAsync(Guid operationId, CancellationToken cancellationToken) =>
        UpdateStatusAsync(operationId, "acknowledged", null, incrementRetry: false, cancellationToken);

    public Task MarkFailedAsync(Guid operationId, string failureMessage, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureMessage);
        return UpdateStatusAsync(operationId, "failed", failureMessage[..Math.Min(failureMessage.Length, 1000)], incrementRetry: true, cancellationToken);
    }

    private async Task UpdateStatusAsync(
        Guid operationId,
        string status,
        string? error,
        bool incrementRetry,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = incrementRetry
            ? "UPDATE outbox SET status = $status, last_error = $error, retry_count = retry_count + 1 WHERE operation_id = $id;"
            : "UPDATE outbox SET status = $status, last_error = $error WHERE operation_id = $id;";
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$error", (object?)error ?? DBNull.Value);
        command.Parameters.AddWithValue("$id", operationId.ToString("D"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(options.Path));
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = options.Path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        };
        var connection = new SqliteConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static async Task EnsureColumnAsync(SqliteConnection connection, string table, string column, string declaration, CancellationToken cancellationToken)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = $"PRAGMA table_info({table});";
        await using var reader = await check.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                return;
        }
        await using var alter = connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {declaration};";
        await alter.ExecuteNonQueryAsync(cancellationToken);
    }
}
