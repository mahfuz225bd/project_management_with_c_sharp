using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Services;

/// <summary>Administrator configuration use cases shared by Projects and Tasks.</summary>
public sealed class ProjectConfigurationService(IProjectConfigurationRepository configuration)
{
    public async Task<IReadOnlyList<ProjectCategoryResponse>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await configuration.GetCategoriesAsync(includeInactive, cancellationToken)).Select(x => new ProjectCategoryResponse(x.CategoryId, x.CategoryName, x.IsActive)).ToArray();

    public async Task<ProjectCategoryResponse> CreateCategoryAsync(RequestActor actor, UpsertProjectCategoryRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var name = NormalizeName(request.CategoryName, "Category name");
        await EnsureCategoryNameAvailableAsync(name, null, cancellationToken);
        var id = await configuration.CreateCategoryAsync(name, request.IsActive, cancellationToken);
        var category = await configuration.GetCategoryAsync(id, cancellationToken) ?? throw new InvalidOperationException("Category creation did not return a record.");
        return new ProjectCategoryResponse(category.CategoryId, category.CategoryName, category.IsActive);
    }

    public async Task<ProjectCategoryResponse> UpdateCategoryAsync(RequestActor actor, int categoryId, UpsertProjectCategoryRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var name = NormalizeName(request.CategoryName, "Category name");
        await EnsureCategoryNameAvailableAsync(name, categoryId, cancellationToken);
        if (!await configuration.UpdateCategoryAsync(categoryId, name, request.IsActive, cancellationToken))
            throw new KeyNotFoundException("Category was not found.");
        var category = await configuration.GetCategoryAsync(categoryId, cancellationToken) ?? throw new KeyNotFoundException("Category was not found.");
        return new ProjectCategoryResponse(category.CategoryId, category.CategoryName, category.IsActive);
    }

    public async Task<IReadOnlyList<ProjectTaskStatusResponse>> GetStatusesAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await configuration.GetStatusesAsync(includeInactive, cancellationToken)).Select(x => new ProjectTaskStatusResponse(x.StatusId, x.StatusName, x.CompletionPercentage, x.IsActive)).ToArray();

    public async Task<ProjectTaskStatusResponse> CreateStatusAsync(RequestActor actor, UpsertProjectTaskStatusRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var id = await configuration.CreateStatusAsync(NormalizeName(request.StatusName, "Status name"), request.CompletionPercentage, request.IsActive, cancellationToken);
        var status = await configuration.GetStatusAsync(id, cancellationToken) ?? throw new InvalidOperationException("Status creation did not return a record.");
        return new ProjectTaskStatusResponse(status.StatusId, status.StatusName, status.CompletionPercentage, status.IsActive);
    }

    public async Task<ProjectTaskStatusResponse> UpdateStatusAsync(RequestActor actor, int statusId, UpsertProjectTaskStatusRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        if (request.CompletionPercentage is < 0 or > 100)
            throw new DomainValidationException("Completion percentage must be between 0 and 100.");
        if (!await configuration.UpdateStatusAsync(statusId, NormalizeName(request.StatusName, "Status name"), request.CompletionPercentage, request.IsActive, cancellationToken))
            throw new KeyNotFoundException("Status was not found.");
        await configuration.RecalculateForStatusCompletionAsync(statusId, request.CompletionPercentage, cancellationToken);
        var status = await configuration.GetStatusAsync(statusId, cancellationToken) ?? throw new KeyNotFoundException("Status was not found.");
        return new ProjectTaskStatusResponse(status.StatusId, status.StatusName, status.CompletionPercentage, status.IsActive);
    }

    public async Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await configuration.GetCurrenciesAsync(includeInactive, cancellationToken)).Select(x => new CurrencyResponse(x.CurrencyCode, x.CurrencyName, x.IsActive)).ToArray();

    public async Task<CurrencyResponse> UpsertCurrencyAsync(RequestActor actor, UpsertCurrencyRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var code = request.CurrencyCode.Trim().ToUpperInvariant();
        if (code.Length != 3 || code.Any(c => c is < 'A' or > 'Z'))
            throw new DomainValidationException("Currency code must be a three-letter ISO 4217 code.");
        var name = NormalizeName(request.CurrencyName, "Currency name");
        await configuration.UpsertCurrencyAsync(new Currency(code, name, request.IsActive), cancellationToken);
        return new CurrencyResponse(code, name, request.IsActive);
    }

    public async Task<IReadOnlyList<ProjectPriorityResponse>> GetPrioritiesAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await configuration.GetPrioritiesAsync(includeInactive, cancellationToken)).Select(x => new ProjectPriorityResponse(x.PriorityId, x.PriorityName, x.IsActive)).ToArray();

    public async Task<ProjectPriorityResponse> UpdatePriorityAsync(RequestActor actor, int priorityId, UpdateProjectPriorityRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        if (priorityId is < 1 or > 3)
            throw new DomainValidationException("Priority ID must be 1 (Low), 2 (Medium), or 3 (High); the priority scale is fixed.");
        var name = NormalizeName(request.PriorityName, "Priority name");
        if (!await configuration.UpdatePriorityAsync(priorityId, name, request.IsActive, cancellationToken))
            throw new KeyNotFoundException("Priority was not found. Install the additive project-priority configuration script first.");
        return (await configuration.GetPrioritiesAsync(includeInactive: true, cancellationToken)).Where(x => x.PriorityId == priorityId)
            .Select(x => new ProjectPriorityResponse(x.PriorityId, x.PriorityName, x.IsActive)).Single();
    }

    private static void EnsureAdministrator(RequestActor actor)
    {
        if (actor.Role != UserRole.Administrator)
            throw new UnauthorizedAccessException("Administrator permission is required.");
    }

    private async Task EnsureCategoryNameAvailableAsync(string categoryName, int? currentCategoryId, CancellationToken cancellationToken)
    {
        var existing = await configuration.GetCategoriesAsync(includeInactive: true, cancellationToken);
        if (existing.Any(category => category.CategoryId != currentCategoryId &&
            string.Equals(category.CategoryName, categoryName, StringComparison.OrdinalIgnoreCase)))
            throw new DomainValidationException("Category name is already in use.");
    }

    private static string NormalizeName(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException($"{field} is required.");
        return value.Trim();
    }
}
