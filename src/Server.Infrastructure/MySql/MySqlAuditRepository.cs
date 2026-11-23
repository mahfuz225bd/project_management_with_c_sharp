using Dapper;
using ProjectManagement.Application.Abstractions;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Append-only audit repository. It never exposes an update or delete operation.</summary>
public sealed class MySqlAuditRepository(MySqlConnectionFactory connectionFactory) : IAuditRepository
{
    public async Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string sql = """
            INSERT INTO project_task_audit_events
                (actor_employee_id, action_name, target_type, target_id, outcome, project_id, task_id, before_summary, after_summary, correlation_id)
            VALUES
                (@ActorEmployeeId, @ActionName, @TargetType, @TargetId, @Outcome, @ProjectId, @TaskId,
                 CAST(@BeforeSummary AS JSON), CAST(@AfterSummary AS JSON), @CorrelationId);
            """;
        await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            auditEvent.ActorEmployeeId,
            auditEvent.ActionName,
            auditEvent.TargetType,
            auditEvent.TargetId,
            auditEvent.Outcome,
            auditEvent.ProjectId,
            auditEvent.TaskId,
            BeforeSummary = auditEvent.BeforeSummary ?? "null",
            AfterSummary = auditEvent.AfterSummary ?? "null",
            CorrelationId = auditEvent.CorrelationId?.ToString("D")
        }, cancellationToken: cancellationToken));
    }
}
