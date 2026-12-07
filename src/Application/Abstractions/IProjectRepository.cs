using ProjectManagement.Domain.Entities;
using ProjectManagement.Contracts.Projects;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Server-side Project persistence boundary; implementations apply no client-provided authorization.</summary>
public interface IProjectRepository
{
    Task<(IReadOnlyList<Project> Items, int TotalCount)> GetPageAsync(ProjectQuery query, CancellationToken cancellationToken);
    Task<Project?> GetByIdAsync(int projectId, CancellationToken cancellationToken);
    Task<int> CreateAsync(ProjectDraft draft, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(int projectId, ProjectDraft draft, long expectedVersion, CancellationToken cancellationToken);
    Task<bool> SetArchiveStateAsync(int projectId, bool isArchived, int actorEmployeeId, long expectedVersion, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int projectId, long expectedVersion, CancellationToken cancellationToken);
    Task<bool> HasTasksAsync(int projectId, CancellationToken cancellationToken);
    Task RecalculateCompletionAsync(int projectId, CancellationToken cancellationToken);
}

/// <summary>Server-side Project list filtering. Employee visibility is expressed by employee ID only after the caller is authorized.</summary>
public sealed record ProjectQuery(int Page, int PageSize, string? Search, bool IncludeArchived, int? VisibleToEmployeeId, IReadOnlyList<ListFilterCondition>? Filters = null, string FilterLogic = "AND");

/// <summary>Validated values persisted for a Project create or update.</summary>
public sealed record ProjectDraft(string ProjectName, string? Notes, int ManagerEmployeeId, int CategoryId, DateOnly? BeginDate, DateOnly? EndDate, decimal? Budget, decimal? BudgetInDays, string CurrencyCode, int Priority, int StatusId, string? Location);
