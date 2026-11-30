using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Persistence boundary for administrator-managed Project categories, statuses, and currencies.</summary>
public interface IProjectConfigurationRepository
{
    Task<IReadOnlyList<ProjectCategory>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<ProjectCategory?> GetCategoryAsync(int categoryId, CancellationToken cancellationToken);
    Task<int> CreateCategoryAsync(string categoryName, bool isActive, CancellationToken cancellationToken);
    Task<bool> UpdateCategoryAsync(int categoryId, string categoryName, bool isActive, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProjectTaskStatus>> GetStatusesAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<ProjectTaskStatus?> GetStatusAsync(int statusId, CancellationToken cancellationToken);
    Task<int> CreateStatusAsync(string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken);
    Task<bool> UpdateStatusAsync(int statusId, string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken);
    Task RecalculateForStatusCompletionAsync(int statusId, decimal completionPercentage, CancellationToken cancellationToken);
    Task<IReadOnlyList<Currency>> GetCurrenciesAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<Currency?> GetCurrencyAsync(string currencyCode, CancellationToken cancellationToken);
    Task<bool> UpsertCurrencyAsync(Currency currency, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProjectPriority>> GetPrioritiesAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<bool> UpdatePriorityAsync(int priorityId, string priorityName, bool isActive, CancellationToken cancellationToken);
}
