using Dapper;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Read-only project repository pending owner approval of project permissions.</summary>
public sealed class MySqlProjectRepository(MySqlConnectionFactory connectionFactory) : IProjectRepository
{
    private const string Sql = """
        SELECT project_id AS ProjectId, project_name AS ProjectName, priority AS Priority, status AS Status,
               begin_date AS BeginDate, end_date AS EndDate, budget_in_days AS BudgetInDays, budget AS Budget,
               notes AS Notes, employee_id AS EmployeeId
        FROM projects
        """;

    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<ProjectRow>(new CommandDefinition(Sql, cancellationToken: cancellationToken));
        return rows.Select(Map).ToArray();
    }

    public async Task<Project?> GetByIdAsync(int projectId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<ProjectRow>(new CommandDefinition(
            $"{Sql} WHERE project_id = @projectId;", new { projectId }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    private static Project Map(ProjectRow row) => new(row.ProjectId, row.ProjectName, row.Priority, row.Status,
        row.BeginDate is null ? null : DateOnly.FromDateTime(row.BeginDate.Value),
        row.EndDate is null ? null : DateOnly.FromDateTime(row.EndDate.Value), row.BudgetInDays, row.Budget, row.Notes, row.EmployeeId);

    private sealed class ProjectRow
    {
        public int ProjectId { get; init; }
        public required string ProjectName { get; init; }
        public int? Priority { get; init; }
        public int? Status { get; init; }
        public DateTime? BeginDate { get; init; }
        public DateTime? EndDate { get; init; }
        public decimal? BudgetInDays { get; init; }
        public decimal? Budget { get; init; }
        public string? Notes { get; init; }
        public int? EmployeeId { get; init; }
    }
}
