using Dapper;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Read-only task repository that keeps assigned_to opaque.</summary>
public sealed class MySqlTaskRepository(MySqlConnectionFactory connectionFactory) : ITaskRepository
{
    private const string Sql = """
        SELECT task_id AS TaskId, project_id AS ProjectId, title AS Title, priority AS Priority, status AS Status,
               cost AS Cost, cost_in_days AS CostInDays, percentage_of_completion AS PercentageOfCompletion,
               assigned_to AS AssignedTo, description AS Description, start_date AS StartDate, due_date AS DueDate,
               employee_id AS EmployeeId
        FROM tasks
        """;

    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<TaskRow>(new CommandDefinition(Sql, cancellationToken: cancellationToken));
        return rows.Select(Map).ToArray();
    }

    public async Task<TaskItem?> GetByIdAsync(int taskId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<TaskRow>(new CommandDefinition(
            $"{Sql} WHERE task_id = @taskId;", new { taskId }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    private static TaskItem Map(TaskRow row) => new(row.TaskId, row.ProjectId, row.Title, row.Priority, row.Status,
        row.Cost, row.CostInDays, row.PercentageOfCompletion, row.AssignedTo, row.Description,
        row.StartDate is null ? null : DateOnly.FromDateTime(row.StartDate.Value),
        row.DueDate is null ? null : DateOnly.FromDateTime(row.DueDate.Value), row.EmployeeId);

    private sealed class TaskRow
    {
        public int TaskId { get; init; }
        public int ProjectId { get; init; }
        public required string Title { get; init; }
        public int? Priority { get; init; }
        public int? Status { get; init; }
        public decimal? Cost { get; init; }
        public decimal? CostInDays { get; init; }
        public decimal? PercentageOfCompletion { get; init; }
        public int? AssignedTo { get; init; }
        public string? Description { get; init; }
        public DateTime? StartDate { get; init; }
        public DateTime? DueDate { get; init; }
        public int? EmployeeId { get; init; }
    }
}
