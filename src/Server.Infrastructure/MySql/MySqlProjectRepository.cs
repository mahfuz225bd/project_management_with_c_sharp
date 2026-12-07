using Dapper;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Dapper Project repository. Authorization remains in the application layer and list query construction.</summary>
public sealed class MySqlProjectRepository(MySqlConnectionFactory connectionFactory) : IProjectRepository
{
    private const string Sql = """
        SELECT project_id AS ProjectId, project_name AS ProjectName, priority AS Priority, status AS Status,
               begin_date AS BeginDate, end_date AS EndDate, budget_in_days AS BudgetInDays, budget AS Budget,
               notes AS Notes, employee_id AS EmployeeId, category_id AS CategoryId,
               percentage_of_completion AS PercentageOfCompletion, location AS Location, currency_code AS CurrencyCode,
               is_archived AS IsArchived, archived_at AS ArchivedAt, archived_by_employee_id AS ArchivedByEmployeeId,
               record_version AS RecordVersion
        FROM projects p
        """;

    public async Task<(IReadOnlyList<Project> Items, int TotalCount)> GetPageAsync(ProjectQuery query, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var parameters = new DynamicParameters(new { search = string.IsNullOrWhiteSpace(query.Search) ? null : $"%{query.Search.Trim()}%", query.IncludeArchived, query.VisibleToEmployeeId, take = query.PageSize, skip = (query.Page - 1) * query.PageSize });
        var where = BuildWhere(query, parameters);
        var command = $"{Sql} {where} ORDER BY is_archived, project_name, project_id LIMIT @take OFFSET @skip; SELECT COUNT(*) FROM projects p {where};";
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(command, parameters, cancellationToken: cancellationToken));
        var rows = (await results.ReadAsync<ProjectRow>()).Select(Map).ToArray();
        var count = await results.ReadSingleAsync<int>();
        return (rows, count);
    }

    public async Task<Project?> GetByIdAsync(int projectId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<ProjectRow>(new CommandDefinition(
            $"{Sql} WHERE project_id = @projectId;", new { projectId }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    public async Task<int> CreateAsync(ProjectDraft draft, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string insert = """
            INSERT INTO projects (project_name, priority, status, begin_date, end_date, budget_in_days, budget, notes, employee_id, category_id, percentage_of_completion, location, currency_code)
            VALUES (@ProjectName, @Priority, @StatusId, @BeginDate, @EndDate, @BudgetInDays, @Budget, @Notes, @ManagerEmployeeId, @CategoryId, 0, @Location, @CurrencyCode);
            SELECT LAST_INSERT_ID();
            """;
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(insert, draft, cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateAsync(int projectId, ProjectDraft draft, long expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string update = """
            UPDATE projects SET project_name = @ProjectName, priority = @Priority, status = @StatusId,
                begin_date = @BeginDate, end_date = @EndDate, budget_in_days = @BudgetInDays, budget = @Budget,
                notes = @Notes, employee_id = @ManagerEmployeeId, category_id = @CategoryId,
                location = @Location, currency_code = @CurrencyCode, record_version = record_version + 1
            WHERE project_id = @projectId AND record_version = @expectedVersion;
            """;
        return await connection.ExecuteAsync(new CommandDefinition(update, new { projectId, expectedVersion, draft.ProjectName, draft.Priority, draft.StatusId, draft.BeginDate, draft.EndDate, draft.BudgetInDays, draft.Budget, draft.Notes, draft.ManagerEmployeeId, draft.CategoryId, draft.Location, draft.CurrencyCode }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> SetArchiveStateAsync(int projectId, bool isArchived, int actorEmployeeId, long expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string update = """
            UPDATE projects SET is_archived = @isArchived,
                archived_at = CASE WHEN @isArchived THEN UTC_TIMESTAMP(6) ELSE NULL END,
                archived_by_employee_id = CASE WHEN @isArchived THEN @actorEmployeeId ELSE NULL END,
                record_version = record_version + 1
            WHERE project_id = @projectId AND record_version = @expectedVersion;
            """;
        return await connection.ExecuteAsync(new CommandDefinition(update, new { projectId, isArchived, actorEmployeeId, expectedVersion }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> DeleteAsync(int projectId, long expectedVersion, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.ExecuteAsync(new CommandDefinition("DELETE FROM projects WHERE project_id = @projectId AND record_version = @expectedVersion;", new { projectId, expectedVersion }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> HasTasksAsync(int projectId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("SELECT EXISTS(SELECT 1 FROM tasks WHERE project_id = @projectId);", new { projectId }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task RecalculateCompletionAsync(int projectId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string update = """
            UPDATE projects p
            LEFT JOIN (
                SELECT project_id,
                       COALESCE(ROUND(SUM(percentage_of_completion * cost_in_days) / NULLIF(SUM(cost_in_days), 0), 2), 0) AS completion
                FROM tasks
                WHERE project_id = @projectId AND is_archived = FALSE AND cost_in_days IS NOT NULL AND cost_in_days > 0
                GROUP BY project_id
            ) t ON t.project_id = p.project_id
            SET p.percentage_of_completion = COALESCE(t.completion, 0), p.record_version = p.record_version + 1
            WHERE p.project_id = @projectId;
            """;
        await connection.ExecuteAsync(new CommandDefinition(update, new { projectId }, cancellationToken: cancellationToken));
    }

    private static string BuildWhere(ProjectQuery query, DynamicParameters parameters)
    {
        var conditions = new List<string> { "1 = 1" };
        if (!query.IncludeArchived)
            conditions.Add("p.is_archived = FALSE");
        if (!string.IsNullOrWhiteSpace(query.Search))
            conditions.Add("""
                (p.project_name LIKE @search OR CAST(p.project_id AS CHAR) LIKE @search
                OR COALESCE(p.notes, '') LIKE @search OR COALESCE(p.location, '') LIKE @search
                OR COALESCE(p.currency_code, '') LIKE @search OR CAST(p.priority AS CHAR) LIKE @search
                OR CAST(p.status AS CHAR) LIKE @search OR CAST(COALESCE(p.budget, 0) AS CHAR) LIKE @search
                OR CAST(COALESCE(p.budget_in_days, 0) AS CHAR) LIKE @search
                OR DATE_FORMAT(p.begin_date, '%Y-%m-%d') LIKE @search OR DATE_FORMAT(p.end_date, '%Y-%m-%d') LIKE @search
                OR CAST(p.percentage_of_completion AS CHAR) LIKE @search
                OR EXISTS (SELECT 1 FROM employees e WHERE e.employee_id = p.employee_id
                    AND CONCAT_WS(' ', e.first_name, e.last_name) LIKE @search)
                OR EXISTS (SELECT 1 FROM project_categories c WHERE c.category_id = p.category_id AND c.category_name LIKE @search)
                OR EXISTS (SELECT 1 FROM project_task_statuses s WHERE s.status_id = p.status AND s.status_name LIKE @search)
                OR EXISTS (SELECT 1 FROM project_task_priorities pr WHERE pr.priority_id = p.priority AND pr.priority_name LIKE @search))
                """);
        if (query.VisibleToEmployeeId.HasValue)
            conditions.Add("(p.employee_id = @VisibleToEmployeeId OR EXISTS (SELECT 1 FROM tasks vt WHERE vt.project_id = p.project_id AND vt.assigned_to = @VisibleToEmployeeId AND vt.is_archived = FALSE))");
        ListFilterSql.Append(conditions, parameters, query.Filters, query.FilterLogic, ProjectManagement.Application.Services.ListFilterEntity.Project);
        return $"WHERE {string.Join(" AND ", conditions)}";
    }

    private static Project Map(ProjectRow row) => new(row.ProjectId, row.ProjectName, row.Priority, row.Status,
        row.BeginDate is null ? null : DateOnly.FromDateTime(row.BeginDate.Value),
        row.EndDate is null ? null : DateOnly.FromDateTime(row.EndDate.Value), row.BudgetInDays, row.Budget, row.Notes, row.EmployeeId, row.CategoryId,
        row.PercentageOfCompletion, row.Location, row.CurrencyCode, row.IsArchived,
        row.ArchivedAt is null ? null : new DateTimeOffset(DateTime.SpecifyKind(row.ArchivedAt.Value, DateTimeKind.Utc)), row.ArchivedByEmployeeId, row.RecordVersion);

    private sealed class ProjectRow
    {
        public int ProjectId { get; init; }
        public required string ProjectName { get; init; }
        public int Priority { get; init; }
        public int Status { get; init; }
        public DateTime? BeginDate { get; init; }
        public DateTime? EndDate { get; init; }
        public decimal? BudgetInDays { get; init; }
        public decimal? Budget { get; init; }
        public string? Notes { get; init; }
        public int EmployeeId { get; init; }
        public int? CategoryId { get; init; }
        public decimal PercentageOfCompletion { get; init; }
        public string? Location { get; init; }
        public string? CurrencyCode { get; init; }
        public bool IsArchived { get; init; }
        public DateTime? ArchivedAt { get; init; }
        public int? ArchivedByEmployeeId { get; init; }
        public long RecordVersion { get; init; }
    }
}
