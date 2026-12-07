using ProjectManagement.Application.Abstractions;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Contracts.Synchronization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ProjectManagement.Application.Services;

/// <summary>Online Task use cases. Employee updates are limited to their assigned Task's status.</summary>
public sealed class TaskService(
    ITaskRepository tasks,
    IProjectRepository projects,
    IEmployeeRepository employees,
    IProjectConfigurationRepository configuration,
    IAuditRepository audit)
{
    public async Task<PagedResponse<TaskListItemResponse>> GetPageAsync(RequestActor actor, int page, int pageSize, string? search, int? projectId, bool includeArchived, CancellationToken cancellationToken, IReadOnlyList<ListFilterCondition>? filters = null, string filterLogic = "AND")
    {
        ValidatePage(page, pageSize);
        int? assignedTo = actor.Role == UserRole.Employee ? actor.EmployeeId : null;
        ListFilterValidator.Validate(filters, filterLogic, ListFilterEntity.Task);
        var result = await tasks.GetPageAsync(new TaskQuery(page, pageSize, search, projectId, includeArchived, assignedTo, filters, filterLogic), cancellationToken);
        var responses = new List<TaskListItemResponse>(result.Items.Count);
        foreach (var task in result.Items)
            responses.Add(await ToListResponseAsync(task, cancellationToken));
        return new PagedResponse<TaskListItemResponse>(responses, result.TotalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<TaskListItemResponse>> GetForProjectAsync(RequestActor actor, int projectId, bool includeArchived, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(projectId, cancellationToken) ?? throw new KeyNotFoundException("Project was not found.");
        if (actor.Role == UserRole.Employee && project.EmployeeId != actor.EmployeeId)
        {
            var own = await tasks.GetForProjectAsync(projectId, actor.EmployeeId, includeArchived, cancellationToken);
            if (own.Count == 0)
                throw new UnauthorizedAccessException("You are not allowed to view this Project's Tasks.");
            return await MapListAsync(own, cancellationToken);
        }

        var rows = await tasks.GetForProjectAsync(projectId, actor.Role == UserRole.Employee ? actor.EmployeeId : null, includeArchived, cancellationToken);
        return await MapListAsync(rows, cancellationToken);
    }

    public async Task<TaskResponse> GetAsync(RequestActor actor, int taskId, CancellationToken cancellationToken)
    {
        var task = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found.");
        EnsureVisible(actor, task);
        return await ToResponseAsync(task, cancellationToken);
    }

    public async Task<TaskResponse> CreateAsync(RequestActor actor, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var (draft, completion) = await ValidateDraftAsync(request, cancellationToken);
        var id = await tasks.CreateAsync(draft, actor.EmployeeId, completion, cancellationToken);
        await projects.RecalculateCompletionAsync(draft.ProjectId, cancellationToken);
        var created = await tasks.GetByIdAsync(id, cancellationToken) ?? throw new InvalidOperationException("Task creation did not return a record.");
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "TaskCreated", "Task", id, "Succeeded", draft.ProjectId, id, null, Summary(created)), cancellationToken);
        return await ToResponseAsync(created, cancellationToken);
    }

    public async Task<TaskResponse> UpdateAsync(RequestActor actor, int taskId, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var before = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found.");
        var (draft, completion) = await ValidateDraftAsync(ToCreateRequest(request), cancellationToken, before);
        if (!await tasks.UpdateAsync(taskId, draft, completion, request.RecordVersion, cancellationToken))
            throw new InvalidOperationException("The Task was changed by another user. Refresh and try again.");
        await projects.RecalculateCompletionAsync(before.ProjectId, cancellationToken);
        if (before.ProjectId != draft.ProjectId)
            await projects.RecalculateCompletionAsync(draft.ProjectId, cancellationToken);

        var updated = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found after update.");
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "TaskUpdated", "Task", taskId, "Succeeded", updated.ProjectId, taskId, Summary(before), Summary(updated)), cancellationToken);
        return await ToResponseAsync(updated, cancellationToken);
    }

    public async Task<TaskResponse> UpdateStatusAsync(RequestActor actor, int taskId, UpdateTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var before = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found.");
        if (!AuthorizationService.CanUpdateAssignedTaskStatus(actor.Role, actor.EmployeeId, before.AssignedTo))
            throw new UnauthorizedAccessException("You may update only the status of a Task assigned to you.");
        var status = await configuration.GetStatusAsync(request.StatusId, cancellationToken);
        if (status is not { IsActive: true })
            throw new DomainValidationException("Status must be active.");
        if (!await tasks.UpdateStatusAsync(taskId, status.StatusId, status.CompletionPercentage, request.RecordVersion, cancellationToken))
            throw new InvalidOperationException("The Task was changed by another user. Refresh and try again.");
        await projects.RecalculateCompletionAsync(before.ProjectId, cancellationToken);
        var updated = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found after update.");
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "TaskStatusUpdated", "Task", taskId, "Succeeded", updated.ProjectId, taskId, Summary(before), Summary(updated)), cancellationToken);
        return await ToResponseAsync(updated, cancellationToken);
    }

    /// <summary>Accepts one queued offline status change exactly once and recalculates the parent Project atomically.</summary>
    public async Task<SyncTaskStatusResponse> SynchronizeStatusAsync(RequestActor actor, SyncTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var before = await tasks.GetByIdAsync(request.TaskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found.");
        if (!AuthorizationService.CanUpdateAssignedTaskStatus(actor.Role, actor.EmployeeId, before.AssignedTo))
            throw new UnauthorizedAccessException("You may synchronize only the status of a Task assigned to you.");
        var status = await configuration.GetStatusAsync(request.StatusId, cancellationToken);
        if (status is not { IsActive: true })
            throw new DomainValidationException("Status must be active.");
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { request.TaskId, request.StatusId, request.BaseVersion, request.ClientCreatedAt }));
        var result = await tasks.UpdateStatusIdempotentlyAsync(request.TaskId, before.ProjectId, status.StatusId, status.CompletionPercentage, request.BaseVersion, actor.EmployeeId, request.OperationId, SHA256.HashData(bytes), cancellationToken);
        if (!result.Succeeded)
            throw new InvalidOperationException("The offline change conflicts with the current server record. Refresh and resolve it explicitly.");
        if (!result.WasPreviouslyAccepted)
        {
            var updated = await tasks.GetByIdAsync(request.TaskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found after synchronization.");
            await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "TaskStatusSynchronized", "Task", request.TaskId, "Succeeded", updated.ProjectId, request.TaskId, Summary(before), Summary(updated), request.OperationId), cancellationToken);
        }
        return new SyncTaskStatusResponse(request.OperationId, result.WasPreviouslyAccepted ? "AlreadyAccepted" : "Accepted", request.TaskId, result.RecordVersion, null);
    }

    public async Task<TaskResponse> SetArchiveStateAsync(RequestActor actor, int taskId, bool archived, long recordVersion, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var before = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found.");
        if (!await tasks.SetArchiveStateAsync(taskId, archived, actor.EmployeeId, recordVersion, cancellationToken))
            throw new InvalidOperationException("The Task was changed by another user. Refresh and try again.");
        await projects.RecalculateCompletionAsync(before.ProjectId, cancellationToken);
        var updated = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found.");
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, archived ? "TaskArchived" : "TaskRestored", "Task", taskId, "Succeeded", updated.ProjectId, taskId, null, Summary(updated)), cancellationToken);
        return await ToResponseAsync(updated, cancellationToken);
    }

    public async Task DeleteAsync(RequestActor actor, int taskId, long recordVersion, CancellationToken cancellationToken)
    {
        EnsureAdministrator(actor);
        var before = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw new KeyNotFoundException("Task was not found.");
        if (!await tasks.DeleteAsync(taskId, recordVersion, cancellationToken))
            throw new InvalidOperationException("The Task was changed by another user or no longer exists.");
        await projects.RecalculateCompletionAsync(before.ProjectId, cancellationToken);
        await audit.WriteAsync(new AuditEvent(actor.EmployeeId, "TaskPermanentlyDeleted", "Task", taskId, "Succeeded", before.ProjectId, taskId, Summary(before), null), cancellationToken);
    }

    private async Task<(TaskDraft Draft, decimal Completion)> ValidateDraftAsync(CreateTaskRequest request, CancellationToken cancellationToken, TaskItem? existing = null)
    {
        if (string.IsNullOrWhiteSpace(request.TaskName))
            throw new DomainValidationException("Task name is required.");
        ProjectTaskRules.ValidatePriority(request.Priority);
        var priority = (await configuration.GetPrioritiesAsync(includeInactive: existing is not null, cancellationToken)).FirstOrDefault(x => x.PriorityId == request.Priority);
        if (priority is null || (!priority.IsActive && existing?.Priority != request.Priority))
            throw new DomainValidationException("Priority must be active.");
        ProjectTaskRules.ValidateDateRange(request.BeginDate, request.EndDate, "Task");
        ProjectTaskRules.ValidateNonNegative(request.Cost, "Task cost");
        ProjectTaskRules.ValidateNonNegative(request.CostInDays, "Task cost in days");
        var project = await projects.GetByIdAsync(request.ProjectId, cancellationToken) ?? throw new DomainValidationException("Parent Project must exist.");
        if (project.IsArchived)
            throw new DomainValidationException("A Task cannot be added to an archived Project.");
        if (request.BeginDate < project.BeginDate || request.EndDate > project.EndDate)
            throw new DomainValidationException("Task dates must fall within the parent Project dates.");
        if (!await employees.IsEnabledAsync(request.AssignedEmployeeId, cancellationToken))
            throw new DomainValidationException("Assigned Employee must be active.");
        var status = await configuration.GetStatusAsync(request.StatusId, cancellationToken);
        if (status is null || (!status.IsActive && existing?.Status != request.StatusId))
            throw new DomainValidationException("Status must be active.");
        return (new TaskDraft(request.TaskName.Trim(), request.Description?.Trim(), request.ProjectId, request.AssignedEmployeeId, request.BeginDate, request.EndDate, request.CostInDays, request.Cost, request.Priority, request.StatusId), status.CompletionPercentage);
    }

    private async Task<IReadOnlyList<TaskListItemResponse>> MapListAsync(IReadOnlyList<TaskItem> rows, CancellationToken cancellationToken)
    {
        var responses = new List<TaskListItemResponse>(rows.Count);
        foreach (var row in rows)
            responses.Add(await ToListResponseAsync(row, cancellationToken));
        return responses;
    }

    private async Task<TaskListItemResponse> ToListResponseAsync(TaskItem task, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(task.AssignedTo, cancellationToken) ?? throw new KeyNotFoundException("Assigned Employee was not found.");
        var project = await projects.GetByIdAsync(task.ProjectId, cancellationToken) ?? throw new KeyNotFoundException("Parent Project was not found.");
        var status = await configuration.GetStatusAsync(task.Status, cancellationToken) ?? throw new KeyNotFoundException("Task status was not found.");
        return new TaskListItemResponse(task.TaskId, task.Title, task.AssignedTo, FullName(employee), task.StartDate, task.DueDate, task.CostInDays, task.Cost, project.CurrencyCode, task.Priority, task.Status, status.StatusName, task.PercentageOfCompletion, task.IsArchived, task.RecordVersion);
    }

    private async Task<TaskResponse> ToResponseAsync(TaskItem task, CancellationToken cancellationToken)
    {
        var assigned = await employees.GetByIdAsync(task.AssignedTo, cancellationToken) ?? throw new KeyNotFoundException("Assigned Employee was not found.");
        var creator = await employees.GetByIdAsync(task.EmployeeId, cancellationToken) ?? throw new KeyNotFoundException("Task creator was not found.");
        var project = await projects.GetByIdAsync(task.ProjectId, cancellationToken) ?? throw new KeyNotFoundException("Parent Project was not found.");
        var status = await configuration.GetStatusAsync(task.Status, cancellationToken) ?? throw new KeyNotFoundException("Task status was not found.");
        return new TaskResponse(task.TaskId, task.Title, task.Description, task.ProjectId, project.ProjectName, task.AssignedTo, FullName(assigned), task.StartDate, task.DueDate, task.CostInDays, task.Cost, project.CurrencyCode, task.Priority, task.Status, status.StatusName, task.PercentageOfCompletion, task.EmployeeId, FullName(creator), task.IsArchived, task.ArchivedAt, task.RecordVersion);
    }

    private static void EnsureAdministrator(RequestActor actor)
    {
        if (!AuthorizationService.CanManageTasks(actor.Role))
            throw new UnauthorizedAccessException("Administrator permission is required.");
    }

    private static void EnsureVisible(RequestActor actor, TaskItem task)
    {
        if (actor.Role == UserRole.Employee && actor.EmployeeId != task.AssignedTo)
            throw new UnauthorizedAccessException("You are not allowed to view this Task.");
    }

    private static void ValidatePage(int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            throw new DomainValidationException("Page must be at least 1 and page size must be between 1 and 100.");
    }

    private static string FullName(Employee employee) => $"{employee.Profile.FirstName} {employee.Profile.LastName}";
    private static string Summary(TaskItem task) => $"{{\"title\":\"{task.Title.Replace("\"", "\\\"")}\",\"statusId\":{task.Status},\"archived\":{task.IsArchived.ToString().ToLowerInvariant()}}}";

    private static CreateTaskRequest ToCreateRequest(UpdateTaskRequest request) => new()
    {
        TaskName = request.TaskName,
        Description = request.Description,
        ProjectId = request.ProjectId,
        AssignedEmployeeId = request.AssignedEmployeeId,
        BeginDate = request.BeginDate,
        EndDate = request.EndDate,
        CostInDays = request.CostInDays,
        Cost = request.Cost,
        Priority = request.Priority,
        StatusId = request.StatusId
    };
}
