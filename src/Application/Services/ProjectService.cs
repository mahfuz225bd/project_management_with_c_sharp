using ProjectManagement.Application.Abstractions;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Services;

/// <summary>Online Project use cases with server-side validation and object authorization.</summary>
public sealed class ProjectService(
    IProjectRepository projects,
    ITaskRepository tasks,
    IEmployeeRepository employees,
    IProjectConfigurationRepository configuration,
    IAuditRepository audit)
{
    public async Task<PagedResponse<ProjectListItemResponse>> GetPageAsync(RequestActor actor, int page, int pageSize, string? search, bool includeArchived, CancellationToken cancellationToken)
    {
        ValidatePage(page, pageSize);
        int? visibleTo = actor.Role == UserRole.Employee ? actor.EmployeeId : null;
        var result = await projects.GetPageAsync(new ProjectQuery(page, pageSize, search, includeArchived, visibleTo), cancellationToken);
        var items = new List<ProjectListItemResponse>(result.Items.Count);
        foreach (var project in result.Items)
            items.Add(await ToListResponseAsync(project, cancellationToken));

        return new PagedResponse<ProjectListItemResponse>(items, result.TotalCount, page, pageSize);
    }

    public async Task<ProjectResponse> GetAsync(RequestActor actor, int projectId, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(projectId, cancellationToken) ?? throw new KeyNotFoundException("Project was not found.");
        await EnsureVisibleAsync(actor, project, cancellationToken);
        return await ToResponseAsync(project, cancellationToken);
    }

    public async Task<ProjectResponse> CreateAsync(RequestActor actor, CreateProjectRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var draft = await ValidateDraftAsync(request, cancellationToken);
        var id = await projects.CreateAsync(draft, cancellationToken);
        var created = await projects.GetByIdAsync(id, cancellationToken) ?? throw new InvalidOperationException("Project creation did not return a record.");
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "ProjectCreated", "Project", id, "Succeeded", id, null, null, Summary(created)), cancellationToken);
        return await ToResponseAsync(created, cancellationToken);
    }

    public async Task<ProjectResponse> UpdateAsync(RequestActor actor, int projectId, UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var before = await projects.GetByIdAsync(projectId, cancellationToken) ?? throw new KeyNotFoundException("Project was not found.");
        var draft = await ValidateDraftAsync(ToCreateRequest(request), cancellationToken, before);
        if (!await projects.UpdateAsync(projectId, draft, request.RecordVersion, cancellationToken))
            throw new InvalidOperationException("The Project was changed by another user. Refresh and try again.");

        var updated = await projects.GetByIdAsync(projectId, cancellationToken) ?? throw new KeyNotFoundException("Project was not found after update.");
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "ProjectUpdated", "Project", projectId, "Succeeded", projectId, null, Summary(before), Summary(updated)), cancellationToken);
        return await ToResponseAsync(updated, cancellationToken);
    }

    public async Task<ProjectResponse> SetArchiveStateAsync(RequestActor actor, int projectId, bool archived, long recordVersion, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        if (!await projects.SetArchiveStateAsync(projectId, archived, actor.EmployeeId, recordVersion, cancellationToken))
            throw new InvalidOperationException("The Project was changed by another user. Refresh and try again.");

        var updated = await projects.GetByIdAsync(projectId, cancellationToken) ?? throw new KeyNotFoundException("Project was not found.");
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, archived ? "ProjectArchived" : "ProjectRestored", "Project", projectId, "Succeeded", projectId, null, null, Summary(updated)), cancellationToken);
        return await ToResponseAsync(updated, cancellationToken);
    }

    public async Task DeleteAsync(RequestActor actor, int projectId, long recordVersion, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        if (await projects.HasTasksAsync(projectId, cancellationToken))
            throw new InvalidOperationException("A Project with Tasks cannot be permanently deleted until its Tasks are explicitly handled.");
        if (!await projects.DeleteAsync(projectId, recordVersion, cancellationToken))
            throw new InvalidOperationException("The Project was changed by another user or no longer exists.");

        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "ProjectPermanentlyDeleted", "Project", projectId, "Succeeded", projectId, null, null, null), cancellationToken);
    }

    private async Task<ProjectDraft> ValidateDraftAsync(CreateProjectRequest request, CancellationToken cancellationToken, Project? existing = null)
    {
        if (string.IsNullOrWhiteSpace(request.ProjectName))
            throw new DomainValidationException("Project name is required.");
        ProjectTaskRules.ValidatePriority(request.Priority);
        var priority = (await configuration.GetPrioritiesAsync(includeInactive: existing is not null, cancellationToken)).FirstOrDefault(x => x.PriorityId == request.Priority);
        if (priority is null || (!priority.IsActive && existing?.Priority != request.Priority))
            throw new DomainValidationException("Priority must be active.");
        ProjectTaskRules.ValidateDateRange(request.BeginDate, request.EndDate, "Project");
        ProjectTaskRules.ValidateNonNegative(request.Budget, "Project budget");
        ProjectTaskRules.ValidateNonNegative(request.BudgetInDays, "Estimated effort budget");

        if (!await employees.IsEnabledAsync(request.ProjectManagerEmployeeId, cancellationToken))
            throw new DomainValidationException("Project Manager must be an active employee.");
        var category = await configuration.GetCategoryAsync(request.CategoryId, cancellationToken);
        if (category is null || (!category.IsActive && existing?.CategoryId != request.CategoryId))
            throw new DomainValidationException("Category must be active.");
        var status = await configuration.GetStatusAsync(request.StatusId, cancellationToken);
        if (status is null || (!status.IsActive && existing?.Status != request.StatusId))
            throw new DomainValidationException("Status must be active.");
        var currency = await configuration.GetCurrencyAsync(request.CurrencyCode.ToUpperInvariant(), cancellationToken);
        if (currency is null || (!currency.IsActive && !string.Equals(existing?.CurrencyCode, request.CurrencyCode, StringComparison.OrdinalIgnoreCase)))
            throw new DomainValidationException("Currency must be a valid active ISO 4217 code.");

        return new ProjectDraft(request.ProjectName.Trim(), request.Description?.Trim(), request.ProjectManagerEmployeeId, request.CategoryId,
            request.BeginDate, request.EndDate, request.Budget, request.BudgetInDays, request.CurrencyCode.ToUpperInvariant(), request.Priority, request.StatusId, request.Location?.Trim());
    }

    private async Task EnsureVisibleAsync(RequestActor actor, Project project, CancellationToken cancellationToken)
    {
        if (actor.Role == UserRole.Administrator || project.EmployeeId == actor.EmployeeId)
            return;
        var ownTasks = await tasks.GetForProjectAsync(project.ProjectId, actor.EmployeeId, includeArchived: false, cancellationToken);
        if (ownTasks.Count == 0)
            throw new UnauthorizedAccessException("You are not allowed to view this Project.");
    }

    private async Task<ProjectListItemResponse> ToListResponseAsync(Project project, CancellationToken cancellationToken)
    {
        var manager = await employees.GetByIdAsync(project.EmployeeId, cancellationToken) ?? throw new KeyNotFoundException("Project Manager was not found.");
        var category = project.CategoryId is { } categoryId
            ? await configuration.GetCategoryAsync(categoryId, cancellationToken)
            : null;
        var status = await configuration.GetStatusAsync(project.Status, cancellationToken) ?? throw new KeyNotFoundException("Project status was not found.");
        return new ProjectListItemResponse(project.ProjectId, project.ProjectName, FullName(manager), category?.CategoryName, project.Priority, await PriorityNameAsync(project.Priority, cancellationToken), project.Status, status.StatusName, project.PercentageOfCompletion, project.CurrencyCode, project.IsArchived, project.RecordVersion);
    }

    private async Task<ProjectResponse> ToResponseAsync(Project project, CancellationToken cancellationToken)
    {
        var manager = await employees.GetByIdAsync(project.EmployeeId, cancellationToken) ?? throw new KeyNotFoundException("Project Manager was not found.");
        var category = project.CategoryId is { } categoryId
            ? await configuration.GetCategoryAsync(categoryId, cancellationToken)
            : null;
        var status = await configuration.GetStatusAsync(project.Status, cancellationToken) ?? throw new KeyNotFoundException("Project status was not found.");
        return new ProjectResponse(project.ProjectId, project.ProjectName, project.Notes, project.EmployeeId, FullName(manager), project.CategoryId, category?.CategoryName, project.BeginDate, project.EndDate, project.Budget, project.BudgetInDays, project.CurrencyCode, project.Priority, await PriorityNameAsync(project.Priority, cancellationToken), project.Status, status.StatusName, project.PercentageOfCompletion, project.Location, project.IsArchived, project.ArchivedAt, project.RecordVersion);
    }

    private static void EnsureAdministrator(RequestActor actor)
    {
        if (!AuthorizationService.CanManageProjects(actor.Role))
            throw new UnauthorizedAccessException("Administrator permission is required.");
    }

    private static void ValidatePage(int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            throw new DomainValidationException("Page must be at least 1 and page size must be between 1 and 100.");
    }

    private static string FullName(Employee employee) => $"{employee.Profile.FirstName} {employee.Profile.LastName}";
    private async Task<string> PriorityNameAsync(int priority, CancellationToken cancellationToken)
    {
        if (priority is < 1 or > 3)
            return $"Unknown ({priority})";
        return (await configuration.GetPrioritiesAsync(includeInactive: true, cancellationToken)).FirstOrDefault(x => x.PriorityId == priority)?.PriorityName
            ?? throw new InvalidOperationException("Priority configuration is missing. Review the manual script under docs/database-migrations/sql-history/create_project_task_priorities.manual.sql before applying it to a backed-up development database.");
    }
    private static string Summary(Project project) => $"{{\"name\":\"{project.ProjectName.Replace("\"", "\\\"")}\",\"statusId\":{project.Status},\"archived\":{project.IsArchived.ToString().ToLowerInvariant()}}}";

    private static CreateProjectRequest ToCreateRequest(UpdateProjectRequest request) => new()
    {
        ProjectName = request.ProjectName,
        Description = request.Description,
        ProjectManagerEmployeeId = request.ProjectManagerEmployeeId,
        CategoryId = request.CategoryId,
        BeginDate = request.BeginDate,
        EndDate = request.EndDate,
        Budget = request.Budget,
        BudgetInDays = request.BudgetInDays,
        CurrencyCode = request.CurrencyCode,
        Priority = request.Priority,
        StatusId = request.StatusId,
        Location = request.Location
    };
}
