using ProjectManagement.Domain.Entities;
using ProjectManagement.Contracts.Projects;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Server-side Task persistence boundary.</summary>
public interface ITaskRepository
{
    Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPageAsync(TaskQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<TaskItem>> GetForProjectAsync(int projectId, int? assignedEmployeeId, bool includeArchived, CancellationToken cancellationToken);
    Task<TaskItem?> GetByIdAsync(int taskId, CancellationToken cancellationToken);
    Task<int> CreateAsync(TaskDraft draft, int actorEmployeeId, decimal completionPercentage, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(int taskId, TaskDraft draft, decimal completionPercentage, long expectedVersion, CancellationToken cancellationToken);
    Task<bool> UpdateStatusAsync(int taskId, int statusId, decimal completionPercentage, long expectedVersion, CancellationToken cancellationToken);
    Task<IdempotentTaskStatusResult> UpdateStatusIdempotentlyAsync(int taskId, int projectId, int statusId, decimal completionPercentage, long expectedVersion, int actorEmployeeId, Guid operationId, byte[] requestHash, CancellationToken cancellationToken);
    Task<bool> SetArchiveStateAsync(int taskId, bool isArchived, int actorEmployeeId, long expectedVersion, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int taskId, long expectedVersion, CancellationToken cancellationToken);
}

/// <summary>Server-side Task list filtering.</summary>
public sealed record TaskQuery(int Page, int PageSize, string? Search, int? ProjectId, bool IncludeArchived, int? AssignedEmployeeId, IReadOnlyList<ListFilterCondition>? Filters = null, string FilterLogic = "AND");

/// <summary>Validated Task values persisted for a create or update.</summary>
public sealed record TaskDraft(string Title, string? Description, int ProjectId, int AssignedEmployeeId, DateOnly? BeginDate, DateOnly? EndDate, decimal? CostInDays, decimal? Cost, int Priority, int StatusId);

/// <summary>Result of one idempotent offline Task-status operation.</summary>
public sealed record IdempotentTaskStatusResult(bool Succeeded, bool WasPreviouslyAccepted, long RecordVersion);
