using System.Text.Json;
using Microsoft.Data.Sqlite;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Contracts.Synchronization;
using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Infrastructure.Local;

/// <summary>Authorized local Project/Task cache plus transactional outbox. SQLite never authorizes an operation.</summary>
public sealed partial class SqliteLocalStore
{
    public async Task<OutboxSummary> GetOutboxSummaryAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT status, COUNT(*) FROM outbox GROUP BY status;";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var pending = 0;
        var conflicts = 0;
        var failed = 0;
        while (await reader.ReadAsync(cancellationToken))
        {
            switch (reader.GetString(0))
            {
                case "pending":
                case "processing": pending += reader.GetInt32(1); break;
                case "conflict": conflicts += reader.GetInt32(1); break;
                case "failed": failed += reader.GetInt32(1); break;
            }
        }
        return new OutboxSummary(pending, conflicts, failed);
    }
    public async Task CacheStatusesAsync(int employeeId, IEnumerable<ProjectTaskStatusResponse> statuses, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, "DELETE FROM status_cache WHERE employee_id = $employeeId;", new Dictionary<string, object?> { ["$employeeId"] = employeeId }, cancellationToken);
        foreach (var status in statuses)
        {
            await ExecuteAsync(connection, transaction, "INSERT INTO status_cache (employee_id, status_id, status_name, completion_percentage, is_active, cached_at) VALUES ($employeeId, $statusId, $statusName, $completion, $isActive, $cachedAt);", new Dictionary<string, object?> { ["$employeeId"] = employeeId, ["$statusId"] = status.StatusId, ["$statusName"] = status.StatusName, ["$completion"] = status.CompletionPercentage, ["$isActive"] = status.IsActive ? 1 : 0, ["$cachedAt"] = DateTimeOffset.UtcNow.ToString("O") }, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectTaskStatusResponse>> GetCachedStatusesAsync(int employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT status_id, status_name, completion_percentage, is_active FROM status_cache WHERE employee_id = $employeeId AND is_active = 1 ORDER BY status_id;";
        command.Parameters.AddWithValue("$employeeId", employeeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = new List<ProjectTaskStatusResponse>();
        while (await reader.ReadAsync(cancellationToken))
            results.Add(new ProjectTaskStatusResponse(reader.GetInt32(0), reader.GetString(1), reader.GetDecimal(2), reader.GetBoolean(3)));
        return results;
    }

    public async Task CacheProjectsAsync(int employeeId, IEnumerable<ProjectListItemResponse> projects, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, "DELETE FROM project_cache WHERE employee_id = $employeeId;", new Dictionary<string, object?> { ["$employeeId"] = employeeId }, cancellationToken);
        foreach (var project in projects)
        {
            await ExecuteAsync(connection, transaction, """
                INSERT INTO project_cache (employee_id, project_id, project_name, manager_name, category_name, priority, priority_name, status_id, status_name, completion_percentage, currency_code, is_archived, record_version, cached_at)
                VALUES ($employeeId, $projectId, $projectName, $managerName, $categoryName, $priority, $priorityName, $statusId, $statusName, $completion, $currencyCode, $isArchived, $recordVersion, $cachedAt);
                """, ProjectParameters(employeeId, project), cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectListItemResponse>> GetCachedProjectsAsync(int employeeId, bool includeArchived, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT project_id, project_name, manager_name, category_name, priority, priority_name, status_id, status_name, completion_percentage, currency_code, is_archived, record_version FROM project_cache WHERE employee_id = $employeeId AND ($includeArchived = 1 OR is_archived = 0) ORDER BY project_name;";
        command.Parameters.AddWithValue("$employeeId", employeeId);
        command.Parameters.AddWithValue("$includeArchived", includeArchived ? 1 : 0);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = new List<ProjectListItemResponse>();
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new ProjectListItemResponse(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetInt32(4), reader.GetString(5), reader.GetInt32(6), reader.GetString(7), reader.GetDecimal(8), reader.GetString(9), reader.GetBoolean(10), reader.GetInt64(11)));
        }
        return results;
    }

    public async Task CacheTasksAsync(int employeeId, int projectId, IEnumerable<TaskListItemResponse> tasks, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, "DELETE FROM task_cache WHERE employee_id = $employeeId AND project_id = $projectId AND is_pending = 0;", new Dictionary<string, object?> { ["$employeeId"] = employeeId, ["$projectId"] = projectId }, cancellationToken);
        foreach (var task in tasks)
        {
            await ExecuteAsync(connection, transaction, """
                INSERT INTO task_cache (employee_id, task_id, task_name, project_id, assigned_employee_id, assigned_employee_name, begin_date, end_date, cost_in_days, cost, currency_code, priority, status_id, status_name, completion_percentage, is_archived, record_version, is_pending, cached_at)
                VALUES ($employeeId, $taskId, $taskName, $projectId, $assignedEmployeeId, $assignedEmployeeName, $beginDate, $endDate, $costInDays, $cost, $currencyCode, $priority, $statusId, $statusName, $completion, $isArchived, $recordVersion, 0, $cachedAt)
                ON CONFLICT(employee_id, task_id) DO UPDATE SET
                    task_name = excluded.task_name, project_id = excluded.project_id, assigned_employee_id = excluded.assigned_employee_id,
                    assigned_employee_name = excluded.assigned_employee_name, begin_date = excluded.begin_date, end_date = excluded.end_date,
                    cost_in_days = excluded.cost_in_days, cost = excluded.cost, currency_code = excluded.currency_code, priority = excluded.priority,
                    status_id = CASE WHEN task_cache.is_pending = 1 THEN task_cache.status_id ELSE excluded.status_id END,
                    status_name = CASE WHEN task_cache.is_pending = 1 THEN task_cache.status_name ELSE excluded.status_name END,
                    completion_percentage = CASE WHEN task_cache.is_pending = 1 THEN task_cache.completion_percentage ELSE excluded.completion_percentage END,
                    is_archived = excluded.is_archived, record_version = CASE WHEN task_cache.is_pending = 1 THEN task_cache.record_version ELSE excluded.record_version END,
                    cached_at = excluded.cached_at;
                """, TaskParameters(employeeId, projectId, task), cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskListItemResponse>> GetCachedTasksAsync(int employeeId, int projectId, bool includeArchived, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT task_id, task_name, assigned_employee_id, assigned_employee_name, begin_date, end_date, cost_in_days, cost, currency_code, priority, status_id, status_name, completion_percentage, is_archived, record_version FROM task_cache WHERE employee_id = $employeeId AND project_id = $projectId AND ($includeArchived = 1 OR is_archived = 0) ORDER BY end_date, task_id;";
        command.Parameters.AddWithValue("$employeeId", employeeId);
        command.Parameters.AddWithValue("$projectId", projectId);
        command.Parameters.AddWithValue("$includeArchived", includeArchived ? 1 : 0);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = new List<TaskListItemResponse>();
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new TaskListItemResponse(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3), ParseDate(reader, 4), ParseDate(reader, 5), ReadDecimal(reader, 6), ReadDecimal(reader, 7), reader.GetString(8), reader.GetInt32(9), reader.GetInt32(10), reader.GetString(11), reader.GetDecimal(12), reader.GetBoolean(13), reader.GetInt64(14)));
        }
        return results;
    }

    public async Task QueueTaskStatusAsync(int employeeId, TaskListItemResponse task, ProjectTaskStatusResponse status, CancellationToken cancellationToken)
    {
        var operationId = Guid.NewGuid();
        var payload = new SyncTaskStatusRequest { OperationId = operationId, TaskId = task.TaskId, StatusId = status.StatusId, BaseVersion = task.RecordVersion, ClientCreatedAt = DateTimeOffset.UtcNow };
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, "UPDATE task_cache SET status_id = $statusId, status_name = $statusName, completion_percentage = $completion, is_pending = 1, cached_at = $cachedAt WHERE employee_id = $employeeId AND task_id = $taskId;", new Dictionary<string, object?> { ["$statusId"] = status.StatusId, ["$statusName"] = status.StatusName, ["$completion"] = status.CompletionPercentage, ["$cachedAt"] = DateTimeOffset.UtcNow.ToString("O"), ["$employeeId"] = employeeId, ["$taskId"] = task.TaskId }, cancellationToken);
        await ExecuteAsync(connection, transaction, "INSERT INTO outbox (operation_id, operation_type, payload, created_at, retry_count, last_error, status, employee_id, base_version) VALUES ($id, 'task.status.update', $payload, $created, 0, NULL, 'pending', $employeeId, $baseVersion);", new Dictionary<string, object?> { ["$id"] = operationId.ToString("D"), ["$payload"] = JsonSerializer.Serialize(payload), ["$created"] = payload.ClientCreatedAt.ToString("O"), ["$employeeId"] = employeeId, ["$baseVersion"] = task.RecordVersion }, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SyncTaskStatusRequest>> GetPendingTaskStatusAsync(CancellationToken cancellationToken)
    {
        var operations = await GetPendingAsync(500, cancellationToken);
        return operations.Where(x => x.OperationType == "task.status.update").Select(x => JsonSerializer.Deserialize<SyncTaskStatusRequest>(x.Payload) ?? throw new InvalidOperationException("Queued Task-status operation is invalid.")).ToArray();
    }

    public async Task MarkTaskStatusSynchronizedAsync(SyncTaskStatusResponse response, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, "UPDATE task_cache SET record_version = $recordVersion, is_pending = 0, cached_at = $cachedAt WHERE task_id = $taskId;", new Dictionary<string, object?> { ["$recordVersion"] = response.RecordVersion, ["$cachedAt"] = DateTimeOffset.UtcNow.ToString("O"), ["$taskId"] = response.TaskId }, cancellationToken);
        await ExecuteAsync(connection, transaction, "UPDATE outbox SET status = 'acknowledged', last_error = NULL WHERE operation_id = $operationId;", new Dictionary<string, object?> { ["$operationId"] = response.OperationId.ToString("D") }, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task MarkConflictAsync(Guid operationId, string message, CancellationToken cancellationToken) => UpdateStatusAsync(operationId, "conflict", message[..Math.Min(message.Length, 1000)], false, cancellationToken);

    private static Dictionary<string, object?> ProjectParameters(int employeeId, ProjectListItemResponse project) => new()
    {
        ["$employeeId"] = employeeId, ["$projectId"] = project.ProjectId, ["$projectName"] = project.ProjectName, ["$managerName"] = project.ProjectManagerName,
        ["$categoryName"] = project.CategoryName, ["$priority"] = project.Priority, ["$priorityName"] = project.PriorityName, ["$statusId"] = project.StatusId,
        // Legacy Projects can have no currency until the user repairs the configuration.
        // Preserve their readability in the existing non-null local cache column.
        ["$statusName"] = project.StatusName, ["$completion"] = project.PercentageOfCompletion, ["$currencyCode"] = project.CurrencyCode ?? string.Empty,
        ["$isArchived"] = project.IsArchived ? 1 : 0, ["$recordVersion"] = project.RecordVersion, ["$cachedAt"] = DateTimeOffset.UtcNow.ToString("O")
    };

    private static Dictionary<string, object?> TaskParameters(int employeeId, int projectId, TaskListItemResponse task) => new()
    {
        ["$employeeId"] = employeeId, ["$taskId"] = task.TaskId, ["$taskName"] = task.TaskName, ["$projectId"] = projectId,
        ["$assignedEmployeeId"] = task.AssignedEmployeeId, ["$assignedEmployeeName"] = task.AssignedEmployeeName,
        ["$beginDate"] = task.BeginDate?.ToString("O", System.Globalization.CultureInfo.InvariantCulture), ["$endDate"] = task.EndDate?.ToString("O", System.Globalization.CultureInfo.InvariantCulture), ["$costInDays"] = task.CostInDays,
        // Older projects may not yet have a configured currency. Keep their tasks cacheable;
        // the API contract intentionally models the inherited currency as nullable.
        ["$cost"] = task.Cost, ["$currencyCode"] = task.CurrencyCode ?? string.Empty, ["$priority"] = task.Priority, ["$statusId"] = task.StatusId,
        ["$statusName"] = task.StatusName, ["$completion"] = task.CompletionPercentage, ["$isArchived"] = task.IsArchived ? 1 : 0,
        ["$recordVersion"] = task.RecordVersion, ["$cachedAt"] = DateTimeOffset.UtcNow.ToString("O")
    };

    private static DateOnly? ParseDate(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : DateOnly.Parse(reader.GetString(ordinal), System.Globalization.CultureInfo.InvariantCulture);
    private static decimal? ReadDecimal(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);

    private static async Task ExecuteAsync(SqliteConnection connection, SqliteTransaction transaction, string sql, IReadOnlyDictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

/// <summary>Local outbox state rendered by the accessible sync screen.</summary>
public sealed record OutboxSummary(int Pending, int Conflicts, int Failed);
