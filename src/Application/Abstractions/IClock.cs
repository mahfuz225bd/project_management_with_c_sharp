namespace ProjectManagement.Application.Abstractions;

/// <summary>Clock abstraction for deterministic security and synchronization tests.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
