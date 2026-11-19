using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Read boundary for tasks until the owner approves task visibility and editing rules.</summary>
public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken);
    Task<TaskItem?> GetByIdAsync(int taskId, CancellationToken cancellationToken);
}
