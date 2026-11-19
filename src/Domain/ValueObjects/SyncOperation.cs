namespace ProjectManagement.Domain.ValueObjects;

/// <summary>Lifecycle states for a local operation that must never be silently discarded.</summary>
public enum SyncOperationStatus
{
    Pending,
    Processing,
    Conflict,
    Failed,
    Acknowledged
}

/// <summary>Immutable operation identity used for idempotent outbox processing.</summary>
public sealed record SyncOperation(
    Guid OperationId,
    string OperationType,
    string Payload,
    DateTimeOffset CreatedAt,
    int AttemptCount,
    SyncOperationStatus Status,
    string? LastError)
{
    public SyncOperation(Guid operationId, string operationType, string payload, DateTimeOffset createdAt)
        : this(operationId, operationType, payload, createdAt, 0, SyncOperationStatus.Pending, null)
    {
        if (operationId == Guid.Empty)
            throw new DomainValidationException("A sync operation must have a UUID.");
        if (string.IsNullOrWhiteSpace(operationType))
            throw new DomainValidationException("A sync operation type is required.");
        if (string.IsNullOrWhiteSpace(payload))
            throw new DomainValidationException("A sync operation payload is required.");
    }
}
