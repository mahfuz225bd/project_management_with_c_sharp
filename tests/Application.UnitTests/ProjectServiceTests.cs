using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Authentication;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.ValueObjects;

namespace Application.UnitTests;

public sealed class ProjectServiceTests
{
    [Fact]
    public async Task UpdatePreservesExistingInactiveCategoryAndCurrencyAndPersistsSelectedIds()
    {
        var existing = new Project(5, "Before", 2, 1, null, null, null, null, null, 7, 9, 0m, null, "USD", false, null, null, 3);
        var projects = new MutableProjectRepository(existing);
        var employees = new SingleEmployeeRepository(new Employee(7, new EmployeeProfile
        {
            FirstName = "Project", LastName = "Manager", Email = "manager@example.test", JobTitle = "Manager"
        }, "manager", "opaque", UserRole.Employee));
        var configuration = new UpdateConfigurationRepository();
        var service = new ProjectService(projects, null!, employees, configuration, new NullAuditRepository());
        var request = new UpdateProjectRequest
        {
            ProjectName = "After", ProjectManagerEmployeeId = 7, CategoryId = 9, CurrencyCode = "USD", Priority = 2, StatusId = 1,
            RecordVersion = existing.RecordVersion
        };

        var response = await service.UpdateAsync(new RequestActor(0, UserRole.Administrator), existing.ProjectId, request, CancellationToken.None);

        Assert.Equal("After", response.ProjectName);
        Assert.Equal(9, projects.Saved!.CategoryId);
        Assert.Equal("USD", projects.Saved.CurrencyCode);
        Assert.Equal(9, response.CategoryId);
        Assert.Equal("USD", response.CurrencyCode);
        Assert.Equal(existing.RecordVersion + 1, response.RecordVersion);
    }

    [Fact]
    public async Task ReadReturnsLegacyProjectWithUnsetNullableLookups()
    {
        var employee = new Employee(0, new EmployeeProfile
        {
            FirstName = "Admin", LastName = "User", Email = "admin@example.test", JobTitle = "Administrator"
        }, "admin", "not-a-real-credential", UserRole.Administrator);
        var project = new Project(4, "Legacy", 2, 1, null, null, null, null, null, 0, null, 0m, null, null, false, null, null, 1);
        var repository = new SingleProjectRepository(project);
        var configuration = new StatusOnlyConfigurationRepository(new ProjectTaskStatus(1, "Not Started", 0m, true));
        var service = new ProjectService(repository, null!, new SingleEmployeeRepository(employee), configuration, null!);

        var response = await service.GetAsync(new RequestActor(0, UserRole.Administrator), project.ProjectId, CancellationToken.None);

        Assert.Equal(project.ProjectId, response.ProjectId);
        Assert.Null(response.CategoryId);
        Assert.Null(response.CategoryName);
        Assert.Null(response.CurrencyCode);
        Assert.Equal("Not Started", response.StatusName);
    }

    private sealed class SingleProjectRepository(Project project) : IProjectRepository
    {
        public Task<(IReadOnlyList<Project> Items, int TotalCount)> GetPageAsync(ProjectQuery query, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<Project?> GetByIdAsync(int projectId, CancellationToken cancellationToken) => Task.FromResult<Project?>(projectId == project.ProjectId ? project : null);
        public Task<int> CreateAsync(ProjectDraft draft, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateAsync(int projectId, ProjectDraft draft, long expectedVersion, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> SetArchiveStateAsync(int projectId, bool isArchived, int actorEmployeeId, long expectedVersion, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> DeleteAsync(int projectId, long expectedVersion, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> HasTasksAsync(int projectId, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task RecalculateCompletionAsync(int projectId, CancellationToken cancellationToken) => throw new NotImplementedException();
    }

    private sealed class MutableProjectRepository(Project project) : IProjectRepository
    {
        public Project? Saved { get; private set; }
        public Task<(IReadOnlyList<Project> Items, int TotalCount)> GetPageAsync(ProjectQuery query, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<Project?> GetByIdAsync(int projectId, CancellationToken cancellationToken) => Task.FromResult<Project?>(projectId == project.ProjectId ? Saved ?? project : null);
        public Task<int> CreateAsync(ProjectDraft draft, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateAsync(int projectId, ProjectDraft draft, long expectedVersion, CancellationToken cancellationToken)
        {
            if (projectId != project.ProjectId || expectedVersion != project.RecordVersion) return Task.FromResult(false);
            Saved = new Project(project.ProjectId, draft.ProjectName, draft.Priority, draft.StatusId, draft.BeginDate, draft.EndDate, draft.BudgetInDays,
                draft.Budget, draft.Notes, draft.ManagerEmployeeId, draft.CategoryId, project.PercentageOfCompletion, draft.Location,
                draft.CurrencyCode, project.IsArchived, project.ArchivedAt, project.ArchivedByEmployeeId, project.RecordVersion + 1);
            return Task.FromResult(true);
        }
        public Task<bool> SetArchiveStateAsync(int projectId, bool isArchived, int actorEmployeeId, long expectedVersion, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> DeleteAsync(int projectId, long expectedVersion, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> HasTasksAsync(int projectId, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task RecalculateCompletionAsync(int projectId, CancellationToken cancellationToken) => throw new NotImplementedException();
    }

    private sealed class SingleEmployeeRepository(Employee employee) : IEmployeeRepository
    {
        public Task<Employee?> GetByIdAsync(int employeeId, CancellationToken cancellationToken) => Task.FromResult<Employee?>(employeeId == employee.EmployeeId ? employee : null);
        public Task<Employee?> GetByUsernameAsync(string username, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<Employee>> GetPageAsync(string? search, bool includeInactive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<Employee>> GetActiveAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> ExistsAsync(int employeeId, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> IsEnabledAsync(int employeeId, CancellationToken cancellationToken) => Task.FromResult(employeeId == employee.EmployeeId && employee.IsEnabled);
        public Task<int> CountAdministratorAccountsAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateManagementDataAsync(int employeeId, EmployeeProfile profile, string username, bool isEnabled, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task UpdateProfileAsync(int employeeId, EmployeeProfile profile, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task UpdateUsernameAsync(int employeeId, string username, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task SetEnabledAsync(int employeeId, bool isEnabled, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> HasProjectOrTaskReferencesAsync(int employeeId, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task UpdatePasswordHashAsync(int employeeId, string passwordHash, CancellationToken cancellationToken) => throw new NotImplementedException();
    }

    private sealed class StatusOnlyConfigurationRepository(ProjectTaskStatus status) : IProjectConfigurationRepository
    {
        public Task<IReadOnlyList<ProjectCategory>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<ProjectCategory?> GetCategoryAsync(int categoryId, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<int> CreateCategoryAsync(string categoryName, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateCategoryAsync(int categoryId, string categoryName, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<ProjectTaskStatus>> GetStatusesAsync(bool includeInactive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<ProjectTaskStatus?> GetStatusAsync(int statusId, CancellationToken cancellationToken) => Task.FromResult<ProjectTaskStatus?>(statusId == status.StatusId ? status : null);
        public Task<int> CreateStatusAsync(string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateStatusAsync(int statusId, string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task RecalculateForStatusCompletionAsync(int statusId, decimal completionPercentage, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<Currency>> GetCurrenciesAsync(bool includeInactive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<Currency?> GetCurrencyAsync(string currencyCode, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpsertCurrencyAsync(Currency currency, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<ProjectPriority>> GetPrioritiesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProjectPriority>>([new(1, "Low", true), new(2, "Medium", true), new(3, "High", true)]);
        public Task<bool> UpdatePriorityAsync(int priorityId, string priorityName, bool isActive, CancellationToken cancellationToken) => Task.FromResult(false);
    }

    private sealed class UpdateConfigurationRepository : IProjectConfigurationRepository
    {
        private readonly ProjectCategory _category = new(9, "Legacy category", false);
        private readonly ProjectCategory _otherInactiveCategory = new(10, "Other inactive", false);
        private readonly ProjectTaskStatus _status = new(1, "Not Started", 0m, true);
        private readonly Currency _currency = new("USD", "US Dollar", false);
        public Task<IReadOnlyList<ProjectCategory>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProjectCategory>>([_category, _otherInactiveCategory]);
        public Task<ProjectCategory?> GetCategoryAsync(int categoryId, CancellationToken cancellationToken) => Task.FromResult<ProjectCategory?>(categoryId switch { 9 => _category, 10 => _otherInactiveCategory, _ => null });
        public Task<int> CreateCategoryAsync(string categoryName, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateCategoryAsync(int categoryId, string categoryName, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<ProjectTaskStatus>> GetStatusesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProjectTaskStatus>>([_status]);
        public Task<ProjectTaskStatus?> GetStatusAsync(int statusId, CancellationToken cancellationToken) => Task.FromResult<ProjectTaskStatus?>(statusId == _status.StatusId ? _status : null);
        public Task<int> CreateStatusAsync(string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateStatusAsync(int statusId, string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task RecalculateForStatusCompletionAsync(int statusId, decimal completionPercentage, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<Currency>> GetCurrenciesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Currency>>([_currency]);
        public Task<Currency?> GetCurrencyAsync(string currencyCode, CancellationToken cancellationToken) => Task.FromResult<Currency?>(currencyCode == _currency.CurrencyCode ? _currency : null);
        public Task<bool> UpsertCurrencyAsync(Currency currency, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IReadOnlyList<ProjectPriority>> GetPrioritiesAsync(bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ProjectPriority>>([new(2, "Medium", true)]);
        public Task<bool> UpdatePriorityAsync(int priorityId, string priorityName, bool isActive, CancellationToken cancellationToken) => throw new NotImplementedException();
    }

    private sealed class NullAuditRepository : IAuditRepository
    {
        public Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
