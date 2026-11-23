namespace ProjectManagement.Application.Abstractions;

/// <summary>Immutable server-side audit writer for consequential Project/Task operations.</summary>
public interface IAuditRepository
{
    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken);
}

/// <summary>Redacted audit event persisted by the API rather than supplied by the desktop.</summary>
public sealed record AuditEvent(int ActorEmployeeId, string ActionName, string TargetType, int TargetId, string Outcome, int? ProjectId, int? TaskId, string? BeforeSummary, string? AfterSummary, Guid? CorrelationId = null);
