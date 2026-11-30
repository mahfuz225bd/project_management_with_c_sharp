using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain.Entities;

namespace Application.UnitTests;

public sealed class ProjectCategoryManagementTests
{
    [Fact]
    public async Task CategoryCanBeCreatedReadRenamedDeactivatedAndReactivated()
    {
        var repository = new FakeConfigurationRepository();
        var service = new ProjectConfigurationService(repository);
        var administrator = new RequestActor(0, UserRole.Administrator);

        var created = await service.CreateCategoryAsync(administrator, new UpsertProjectCategoryRequest { CategoryName = "  Research  ", IsActive = true }, CancellationToken.None);
        var listed = await service.GetCategoriesAsync(includeInactive: true, CancellationToken.None);
        var renamed = await service.UpdateCategoryAsync(administrator, created.CategoryId, new UpsertProjectCategoryRequest { CategoryName = "Research & Development", IsActive = true }, CancellationToken.None);
        var deactivated = await service.UpdateCategoryAsync(administrator, created.CategoryId, new UpsertProjectCategoryRequest { CategoryName = renamed.CategoryName, IsActive = false }, CancellationToken.None);
        Assert.Empty(await service.GetCategoriesAsync(includeInactive: false, CancellationToken.None));
        Assert.Single(await service.GetCategoriesAsync(includeInactive: true, CancellationToken.None));
        var reactivated = await service.UpdateCategoryAsync(administrator, created.CategoryId, new UpsertProjectCategoryRequest { CategoryName = deactivated.CategoryName, IsActive = true }, CancellationToken.None);

        Assert.Equal("Research", listed.Single().CategoryName);
        Assert.Equal("Research & Development", renamed.CategoryName);
        Assert.False(deactivated.IsActive);
        Assert.True(reactivated.IsActive);
        Assert.Equal(created.CategoryId, reactivated.CategoryId);
        Assert.Single(await service.GetCategoriesAsync(includeInactive: false, CancellationToken.None));
    }

    [Fact]
    public async Task DuplicateCategoryNameIsRejectedIncludingInactiveCategories()
    {
        var repository = new FakeConfigurationRepository();
        var service = new ProjectConfigurationService(repository);
        var administrator = new RequestActor(0, UserRole.Administrator);
        var category = await service.CreateCategoryAsync(administrator, new UpsertProjectCategoryRequest { CategoryName = "Operations", IsActive = false }, CancellationToken.None);

        await Assert.ThrowsAsync<ProjectManagement.Domain.DomainValidationException>(() => service.CreateCategoryAsync(administrator,
            new UpsertProjectCategoryRequest { CategoryName = " operations ", IsActive = true }, CancellationToken.None));
        await Assert.ThrowsAsync<ProjectManagement.Domain.DomainValidationException>(() => service.UpdateCategoryAsync(administrator, category.CategoryId + 1,
            new UpsertProjectCategoryRequest { CategoryName = "OPERATIONS", IsActive = true }, CancellationToken.None));
    }

    private sealed class FakeConfigurationRepository : IProjectConfigurationRepository
    {
        private readonly Dictionary<int, ProjectCategory> _categories = [];
        private int _nextId = 1;
        public Task<IReadOnlyList<ProjectCategory>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProjectCategory>>(_categories.Values.Where(x => includeInactive || x.IsActive).ToArray());
        public Task<ProjectCategory?> GetCategoryAsync(int categoryId, CancellationToken cancellationToken) => Task.FromResult(_categories.GetValueOrDefault(categoryId));
        public Task<int> CreateCategoryAsync(string categoryName, bool isActive, CancellationToken cancellationToken) { var id = _nextId++; _categories[id] = new(id, categoryName, isActive); return Task.FromResult(id); }
        public Task<bool> UpdateCategoryAsync(int categoryId, string categoryName, bool isActive, CancellationToken cancellationToken) { if (!_categories.ContainsKey(categoryId)) return Task.FromResult(false); _categories[categoryId] = new(categoryId, categoryName, isActive); return Task.FromResult(true); }
        public Task<IReadOnlyList<ProjectTaskStatus>> GetStatusesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProjectTaskStatus>>([]);
        public Task<ProjectTaskStatus?> GetStatusAsync(int statusId, CancellationToken cancellationToken) => Task.FromResult<ProjectTaskStatus?>(null);
        public Task<int> CreateStatusAsync(string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken) => Task.FromResult(0);
        public Task<bool> UpdateStatusAsync(int statusId, string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task RecalculateForStatusCompletionAsync(int statusId, decimal completionPercentage, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<Currency>> GetCurrenciesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Currency>>([]);
        public Task<Currency?> GetCurrencyAsync(string currencyCode, CancellationToken cancellationToken) => Task.FromResult<Currency?>(null);
        public Task<bool> UpsertCurrencyAsync(Currency currency, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task<IReadOnlyList<ProjectPriority>> GetPrioritiesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProjectPriority>>([]);
        public Task<bool> UpdatePriorityAsync(int priorityId, string priorityName, bool isActive, CancellationToken cancellationToken) => Task.FromResult(false);
    }
}
