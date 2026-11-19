using System.Text.Json;
using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Application.Services;

/// <summary>Builds idempotent local operations without making a server-side sync claim.</summary>
public sealed class LocalOutboxService
{
    public static SyncOperation Create(string operationType, object payload, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationType);
        var json = JsonSerializer.Serialize(payload);
        return new SyncOperation(Guid.NewGuid(), operationType, json, createdAt);
    }
}
