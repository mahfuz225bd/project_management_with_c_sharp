using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Transactional local outbox boundary. Implementations preserve failed operations for inspection/retry.</summary>
public interface IOutboxStore
{
    Task InitializeAsync(CancellationToken cancellationToken);
    Task EnqueueAsync(SyncOperation operation, CancellationToken cancellationToken);
    Task<IReadOnlyList<SyncOperation>> GetPendingAsync(int maximum, CancellationToken cancellationToken);
    Task MarkProcessingAsync(Guid operationId, CancellationToken cancellationToken);
    Task MarkAcknowledgedAsync(Guid operationId, CancellationToken cancellationToken);
    Task MarkFailedAsync(Guid operationId, string failureMessage, CancellationToken cancellationToken);
}
