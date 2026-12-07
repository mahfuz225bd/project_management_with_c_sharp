using Dapper;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Dapper Task repository. EmployeeId is kept distinct from AssignedTo in every write.</summary>
public sealed class MySqlTaskRepository(MySqlConnectionFactory connectionFactory) : ITaskRepository
{
    private const string Sql = """
        SELECT task_id AS TaskId, project_id AS ProjectId, title AS Title, priority AS Priority, status AS Status,
               cost AS Cost, cost_in_days AS CostInDays, percentage_of_completion AS PercentageOfCompletion,
               assigned_to AS AssignedTo, description AS Description, start_date AS StartDate, due_date AS DueDate,
               employee_id AS EmployeeId, is_archived AS IsArchived, archived_at AS ArchivedAt,
               archived_by_employee_id AS ArchivedByEmployeeId, record_version AS RecordVersion
        FROM tasks t
        """;

    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPageAsync(TaskQuery query, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var parameters = new DynamicParameters(new { search = string.IsNullOrWhiteSpace(query.Search) ? null : $"%{query.Search.Trim()}%", query.ProjectId, query.IncludeArchived, query.AssignedEmployeeId, take = query.PageSize, skip = (query.Page - 1) * query.PageSize });
        var where = BuildWhere(query, parameters);
        var command = $"{Sql} {where} ORDER BY t.is_archived, t.due_date, t.task_id LIMIT @take OFFSET @skip; SELECT COUNT(*) FROM tasks t {where};";
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(command, parameters, cancellationToken: cancellationToken));
        var items = (await results.ReadAsync<TaskRow>()).Select(Map).ToArray();
        var count = await results.ReadSingleAsync<int>();
        return (items, count);
    }

    public async Task<IReadOnlyList<TaskItem>> GetForProjectAsync(int projectId, int? assignedEmployeeId, bool includeArchived, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var query = new TaskQuery(1, 100, null, projectId, includeArchived, assignedEmployeeId);
        var parameters = new DynamicParameters(new { ProjectId = projectId, AssignedEmployeeId = assignedEmployeeId, IncludeArchived = includeArchived });
        var where = BuildWhere(query, parameters);
        var rows = await connection.QueryAsync<TaskRow>(new CommandDefinition($"{Sql} {where} ORDER BY t.due_date, t.task_id;", parameters, cancellationToken: cancellationToken));
        return rows.Select(Map).ToArray();
    }

    public async Task<TaskItem?> GetByIdAsync(int taskId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<TaskRow>(new CommandDefinition(
            $"{Sql} WHERE task_id = @taskId;", new { taskId }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    public async Task<int> CreateAsync(TaskDraft draft, int actorEmployeeId, decimal completionPercentage, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string insert = """
            INSERT INTO tasks (project_id, title, priority, status, cost, cost_in_days, percentage_of_completion, assigned_to, description, start_date, due_date, employee_id)
            VALUES (@ProjectId, @Title, @Priority, @StatusId, @Cost, @CostInDays, @completionPercentage, @AssignedEmployeeId, @Description, @BeginDate, @EndDate, @actorEmployeeId);
            SELECT LAST_INSERT_ID();
            """;
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(insert, new { draft.ProjectId, draft.Title, draft.Priority, draft.StatusId, draft.Cost, draft.CostInDays, completionPercentage, draft.AssignedEmployeeId, draft.Description, BeginDate = draft.BeginDate, EndDate = draft.EndDate, actorEmployeeId }, cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateAsync(int taskId, TaskDraft draft, decimal completionPercentage, long expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string update = """
            UPDATE tasks SET project_id = @ProjectId, title = @Title, priority = @Priority, status = @StatusId,
                cost = @Cost, cost_in_days = @CostInDays, percentage_of_completion = @completionPercentage,
                assigned_to = @AssignedEmployeeId, description = @Description, start_date = @BeginDate, due_date = @EndDate,
                record_version = record_version + 1
            WHERE task_id = @taskId AND record_version = @expectedVersion;
            """;
        return await connection.ExecuteAsync(new CommandDefinition(update, new { taskId, expectedVersion, draft.ProjectId, draft.Title, draft.Priority, draft.StatusId, draft.Cost, draft.CostInDays, completionPercentage, draft.AssignedEmployeeId, draft.Description, BeginDate = draft.BeginDate, EndDate = draft.EndDate }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> UpdateStatusAsync(int taskId, int statusId, decimal completionPercentage, long expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string update = "UPDATE tasks SET status = @statusId, percentage_of_completion = @completionPercentage, record_version = record_version + 1 WHERE task_id = @taskId AND record_version = @expectedVersion;";
        return await connection.ExecuteAsync(new CommandDefinition(update, new { taskId, statusId, completionPercentage, expectedVersion }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<IdempotentTaskStatusResult> UpdateStatusIdempotentlyAsync(int taskId, int projectId, int statusId, decimal completionPercentage, long expectedVersion, int actorEmployeeId, Guid operationId, byte[] requestHash, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var operationIdText = operationId.ToString("D");
        var existing = await connection.QuerySingleOrDefaultAsync<OperationRow>(new CommandDefinition(
            "SELECT employee_id AS EmployeeId, request_hash AS RequestHash, status AS Status, result_json AS ResultJson FROM sync_operations WHERE operation_id = @operationId FOR UPDATE;",
            new { operationId = operationIdText }, transaction, cancellationToken: cancellationToken));
        if (existing is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            if (existing.EmployeeId != actorEmployeeId || !requestHash.SequenceEqual(existing.RequestHash) || !string.Equals(existing.Status, "Accepted", StringComparison.Ordinal))
                return new IdempotentTaskStatusResult(false, false, 0);
            var result = System.Text.Json.JsonSerializer.Deserialize<StoredResult>(existing.ResultJson) ?? throw new InvalidOperationException("Stored synchronization receipt is invalid.");
            return new IdempotentTaskStatusResult(true, true, result.RecordVersion);
        }

        const string updateTask = "UPDATE tasks SET status = @statusId, percentage_of_completion = @completionPercentage, record_version = record_version + 1 WHERE task_id = @taskId AND record_version = @expectedVersion;";
        var affected = await connection.ExecuteAsync(new CommandDefinition(updateTask, new { taskId, statusId, completionPercentage, expectedVersion }, transaction, cancellationToken: cancellationToken));
        if (affected != 1)
        {
            var afterRace = await connection.QuerySingleOrDefaultAsync<OperationRow>(new CommandDefinition(
                "SELECT employee_id AS EmployeeId, request_hash AS RequestHash, status AS Status, result_json AS ResultJson FROM sync_operations WHERE operation_id = @operationId;",
                new { operationId = operationIdText }, transaction, cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
            if (afterRace is not null && afterRace.EmployeeId == actorEmployeeId && requestHash.SequenceEqual(afterRace.RequestHash) && string.Equals(afterRace.Status, "Accepted", StringComparison.Ordinal))
            {
                var result = System.Text.Json.JsonSerializer.Deserialize<StoredResult>(afterRace.ResultJson) ?? throw new InvalidOperationException("Stored synchronization receipt is invalid.");
                return new IdempotentTaskStatusResult(true, true, result.RecordVersion);
            }
            return new IdempotentTaskStatusResult(false, false, 0);
        }

        const string recalculate = """
            UPDATE projects p
            LEFT JOIN (
                SELECT project_id, COALESCE(ROUND(SUM(percentage_of_completion * cost_in_days) / NULLIF(SUM(cost_in_days), 0), 2), 0) AS completion
                FROM tasks WHERE project_id = @projectId AND is_archived = FALSE AND cost_in_days IS NOT NULL AND cost_in_days > 0 GROUP BY project_id
            ) x ON x.project_id = p.project_id
            SET p.percentage_of_completion = COALESCE(x.completion, 0), p.record_version = p.record_version + 1
            WHERE p.project_id = @projectId;
            """;
        await connection.ExecuteAsync(new CommandDefinition(recalculate, new { projectId }, transaction, cancellationToken: cancellationToken));
        var version = await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT record_version FROM tasks WHERE task_id = @taskId;", new { taskId }, transaction, cancellationToken: cancellationToken));
        var resultJson = System.Text.Json.JsonSerializer.Serialize(new StoredResult(version));
        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT INTO sync_operations (operation_id, employee_id, operation_type, request_hash, result_json, status, completed_at) VALUES (@operationId, @actorEmployeeId, 'task.status.update', @requestHash, CAST(@resultJson AS JSON), 'Accepted', UTC_TIMESTAMP(6));",
            new { operationId = operationIdText, actorEmployeeId, requestHash, resultJson }, transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
        return new IdempotentTaskStatusResult(true, false, version);
    }

    public async Task<bool> SetArchiveStateAsync(int taskId, bool isArchived, int actorEmployeeId, long expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string update = """
            UPDATE tasks SET is_archived = @isArchived,
                archived_at = CASE WHEN @isArchived THEN UTC_TIMESTAMP(6) ELSE NULL END,
                archived_by_employee_id = CASE WHEN @isArchived THEN @actorEmployeeId ELSE NULL END,
                record_version = record_version + 1
            WHERE task_id = @taskId AND record_version = @expectedVersion;
            """;
        return await connection.ExecuteAsync(new CommandDefinition(update, new { taskId, isArchived, actorEmployeeId, expectedVersion }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> DeleteAsync(int taskId, long expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.ExecuteAsync(new CommandDefinition("DELETE FROM tasks WHERE task_id = @taskId AND record_version = @expectedVersion;", new { taskId, expectedVersion }, cancellationToken: cancellationToken)) == 1;
    }

    private static string BuildWhere(TaskQuery query, DynamicParameters parameters)
    {
        var conditions = new List<string> { "1 = 1" };
        if (!query.IncludeArchived)
            conditions.Add("t.is_archived = FALSE");
        if (!string.IsNullOrWhiteSpace(query.Search))
            conditions.Add("""
                (t.title LIKE @search OR CAST(t.task_id AS CHAR) LIKE @search
                OR CAST(t.project_id AS CHAR) LIKE @search OR COALESCE(t.description, '') LIKE @search
                OR CAST(t.priority AS CHAR) LIKE @search OR CAST(t.status AS CHAR) LIKE @search
                OR CAST(COALESCE(t.cost, 0) AS CHAR) LIKE @search
                OR CAST(COALESCE(t.cost_in_days, 0) AS CHAR) LIKE @search
                OR CAST(t.percentage_of_completion AS CHAR) LIKE @search
                OR DATE_FORMAT(t.start_date, '%Y-%m-%d') LIKE @search
                OR DATE_FORMAT(t.due_date, '%Y-%m-%d') LIKE @search
                OR EXISTS (SELECT 1 FROM employees ae WHERE ae.employee_id = t.assigned_to
                    AND CONCAT_WS(' ', ae.first_name, ae.last_name) LIKE @search)
                OR EXISTS (SELECT 1 FROM employees ce WHERE ce.employee_id = t.employee_id
                    AND CONCAT_WS(' ', ce.first_name, ce.last_name) LIKE @search)
                OR EXISTS (SELECT 1 FROM projects p WHERE p.project_id = t.project_id
                    AND (p.project_name LIKE @search OR COALESCE(p.currency_code, '') LIKE @search))
                OR EXISTS (SELECT 1 FROM project_task_statuses s WHERE s.status_id = t.status AND s.status_name LIKE @search)
                OR EXISTS (SELECT 1 FROM project_task_priorities pr WHERE pr.priority_id = t.priority AND pr.priority_name LIKE @search))
                """);
        if (query.ProjectId.HasValue)
            conditions.Add("t.project_id = @ProjectId");
        if (query.AssignedEmployeeId.HasValue)
            conditions.Add("t.assigned_to = @AssignedEmployeeId");
        ListFilterSql.Append(conditions, parameters, query.Filters, query.FilterLogic, ProjectManagement.Application.Services.ListFilterEntity.Task);
        return $"WHERE {string.Join(" AND ", conditions)}";
    }

    private static TaskItem Map(TaskRow row) => new(row.TaskId, row.ProjectId, row.Title, row.Priority, row.Status,
        row.Cost, row.CostInDays, row.PercentageOfCompletion, row.AssignedTo, row.Description,
        row.StartDate is null ? null : DateOnly.FromDateTime(row.StartDate.Value),
        row.DueDate is null ? null : DateOnly.FromDateTime(row.DueDate.Value), row.EmployeeId, row.IsArchived,
        row.ArchivedAt is null ? null : new DateTimeOffset(DateTime.SpecifyKind(row.ArchivedAt.Value, DateTimeKind.Utc)), row.ArchivedByEmployeeId, row.RecordVersion);

    private sealed class TaskRow
    {
        public int TaskId { get; init; }
        public int ProjectId { get; init; }
        public required string Title { get; init; }
        public int Priority { get; init; }
        public int Status { get; init; }
        public decimal? Cost { get; init; }
        public decimal? CostInDays { get; init; }
        public decimal PercentageOfCompletion { get; init; }
        public int AssignedTo { get; init; }
        public string? Description { get; init; }
        public DateTime? StartDate { get; init; }
        public DateTime? DueDate { get; init; }
        public int EmployeeId { get; init; }
        public bool IsArchived { get; init; }
        public DateTime? ArchivedAt { get; init; }
        public int? ArchivedByEmployeeId { get; init; }
        public long RecordVersion { get; init; }
    }

    private sealed class OperationRow
    {
        public int EmployeeId { get; init; }
        public required byte[] RequestHash { get; init; }
        public required string Status { get; init; }
        public required string ResultJson { get; init; }
    }

    private sealed record StoredResult(long RecordVersion);
}
