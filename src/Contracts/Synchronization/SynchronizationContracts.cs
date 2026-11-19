using System.ComponentModel.DataAnnotations;

namespace ProjectManagement.Contracts.Synchronization;

/// <summary>Operation submitted to the synchronization boundary.</summary>
public sealed record SyncOperationRequest
{
    [Required]
    public required Guid OperationId { get; init; }

    [Required, MaxLength(100)]
    public required string OperationType { get; init; }

    [Required]
    public required string Payload { get; init; }

    public required DateTimeOffset ClientCreatedAt { get; init; }
}

/// <summary>Safe result for an individual synchronization operation.</summary>
public sealed record SyncOperationResponse(
    Guid OperationId,
    string Status,
    string? Message);

/// <summary>Summary shown by the desktop shell without exposing local credentials.</summary>
public sealed record SyncStatusResponse(
    bool IsOnline,
    int PendingCount,
    DateTimeOffset? LastSuccessfulSyncAt,
    string? LastError);
