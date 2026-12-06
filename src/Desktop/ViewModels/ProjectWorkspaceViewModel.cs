using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using ProjectManagement.Contracts.Authentication;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Infrastructure.Http;
using ProjectManagement.Infrastructure.Local;
using ProjectManagement.Infrastructure.Sync;

namespace Desktop.ViewModels;

/// <summary>MVVM state for the Project form, reusable Task grid, and Task details editor.</summary>
public partial class ProjectWorkspaceViewModel(ProjectManagementApiClient apiClient, ApiSession session, SqliteLocalStore localStore) : ObservableObject
{
    public ObservableCollection<ProjectListItemResponse> Projects { get; } = [];
    public ObservableCollection<TaskListItemResponse> Tasks { get; } = [];
    public ObservableCollection<EmployeeResponse> Employees { get; } = [];
    public ObservableCollection<ProjectCategoryResponse> Categories { get; } = [];
    public ObservableCollection<ProjectTaskStatusResponse> Statuses { get; } = [];
    public ObservableCollection<CurrencyResponse> Currencies { get; } = [];
    public ObservableCollection<PriorityOption> Priorities { get; } = [];

    [ObservableProperty] public partial ProjectListItemResponse? SelectedProject { get; set; }
    [ObservableProperty] public partial TaskListItemResponse? SelectedTask { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IncludeArchived { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = "Load your authorized Projects.";
    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial bool IsTaskEditorOpen { get; set; }
    [ObservableProperty] public partial bool IsTaskDetailsMode { get; set; }
    [ObservableProperty] public partial TaskResponse? TaskDetails { get; set; }
    [ObservableProperty] public partial string TaskProjectName { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskAssignedEmployeeName { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskCreatedByEmployeeName { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskCurrencyCode { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskPriorityName { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskStatusName { get; set; } = string.Empty;
    [ObservableProperty] public partial bool ConfirmPermanentDeletion { get; set; }

    [ObservableProperty] public partial int ProjectId { get; set; }
    [ObservableProperty] public partial long ProjectRecordVersion { get; set; }
    [ObservableProperty] public partial string ProjectName { get; set; } = string.Empty;
    [ObservableProperty] public partial string ProjectDescription { get; set; } = string.Empty;
    [ObservableProperty] public partial int? ProjectManagerEmployeeId { get; set; }
    [ObservableProperty] public partial int? CategoryId { get; set; }
    [ObservableProperty] public partial DateTimeOffset ProjectBeginDate { get; set; } = Today;
    [ObservableProperty] public partial DateTimeOffset ProjectEndDate { get; set; } = Today;
    [ObservableProperty] public partial string ProjectBudget { get; set; } = string.Empty;
    [ObservableProperty] public partial string ProjectEffortBudget { get; set; } = string.Empty;
    [ObservableProperty] public partial string CurrencyCode { get; set; } = string.Empty;
    [ObservableProperty] public partial int? ProjectPriority { get; set; } = 2;
    [ObservableProperty] public partial int? ProjectStatusId { get; set; }
    [ObservableProperty] public partial decimal ProjectCompletion { get; set; }
    [ObservableProperty] public partial string ProjectLocation { get; set; } = string.Empty;
    [ObservableProperty] public partial bool ProjectIsArchived { get; set; }

    [ObservableProperty] public partial int TaskId { get; set; }
    [ObservableProperty] public partial long TaskRecordVersion { get; set; }
    [ObservableProperty] public partial string TaskName { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskDescription { get; set; } = string.Empty;
    [ObservableProperty] public partial int? AssignedEmployeeId { get; set; }
    [ObservableProperty] public partial DateTimeOffset TaskBeginDate { get; set; } = Today;
    [ObservableProperty] public partial DateTimeOffset TaskEndDate { get; set; } = Today;
    [ObservableProperty] public partial string TaskCostInDays { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskCost { get; set; } = string.Empty;
    [ObservableProperty] public partial int? TaskPriority { get; set; } = 2;
    [ObservableProperty] public partial int? TaskStatusId { get; set; }
    [ObservableProperty] public partial decimal TaskCompletion { get; set; }
    [ObservableProperty] public partial bool TaskIsArchived { get; set; }

    public bool IsAdministrator => session.Role == RoleName.Administrator;
    public Visibility AdministratorVisibility => IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EmployeeVisibility => IsAdministrator ? Visibility.Collapsed : Visibility.Visible;
    public Visibility TaskEditorVisibility => IsTaskEditorOpen ? Visibility.Visible : Visibility.Collapsed;
    public Visibility TaskDetailsVisibility => IsTaskEditorOpen && IsTaskDetailsMode ? Visibility.Visible : Visibility.Collapsed;
    public Visibility TaskEditFormVisibility => IsTaskEditorOpen && !IsTaskDetailsMode ? Visibility.Visible : Visibility.Collapsed;
    public string TaskPanelTitle => IsTaskDetailsMode ? "Task details" : TaskId == 0 ? "New task" : IsAdministrator ? "Edit task" : "Update task status";
    public string TaskBeginDateDisplay => TaskBeginDate.ToString("dd MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    public string TaskEndDateDisplay => TaskEndDate.ToString("dd MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    public Visibility BusyVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ProjectActionVisibility => ProjectId > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ArchiveProjectVisibility => ProjectId > 0 && !ProjectIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility RestoreProjectVisibility => ProjectId > 0 && ProjectIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ArchiveTaskVisibility => TaskId > 0 && !TaskIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility RestoreTaskVisibility => TaskId > 0 && TaskIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility MissingProjectConfigurationVisibility => ProjectId > 0 && (CategoryId is null or <= 0 || string.IsNullOrWhiteSpace(CurrencyCode)) ? Visibility.Visible : Visibility.Collapsed;
    public double ProjectCompletionValue => (double)ProjectCompletion;
    public double TaskCompletionValue => (double)TaskCompletion;

    partial void OnIsTaskEditorOpenChanged(bool value) => OnPropertyChanged(nameof(TaskEditorVisibility));
    partial void OnIsTaskDetailsModeChanged(bool value)
    {
        OnPropertyChanged(nameof(TaskDetailsVisibility));
        OnPropertyChanged(nameof(TaskEditFormVisibility));
        OnPropertyChanged(nameof(TaskPanelTitle));
    }
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(BusyVisibility));
    partial void OnProjectIdChanged(int value)
    {
        OnPropertyChanged(nameof(ProjectActionVisibility));
        OnPropertyChanged(nameof(ArchiveProjectVisibility));
        OnPropertyChanged(nameof(RestoreProjectVisibility));
        OnPropertyChanged(nameof(MissingProjectConfigurationVisibility));
    }
    partial void OnProjectIsArchivedChanged(bool value)
    {
        OnPropertyChanged(nameof(ArchiveProjectVisibility));
        OnPropertyChanged(nameof(RestoreProjectVisibility));
    }
    partial void OnTaskIdChanged(int value)
    {
        OnPropertyChanged(nameof(TaskPanelTitle));
        OnPropertyChanged(nameof(ArchiveTaskVisibility));
        OnPropertyChanged(nameof(RestoreTaskVisibility));
    }
    partial void OnTaskIsArchivedChanged(bool value)
    {
        OnPropertyChanged(nameof(ArchiveTaskVisibility));
        OnPropertyChanged(nameof(RestoreTaskVisibility));
    }
    partial void OnCategoryIdChanged(int? value) => OnPropertyChanged(nameof(MissingProjectConfigurationVisibility));
    partial void OnCurrencyCodeChanged(string value) => OnPropertyChanged(nameof(MissingProjectConfigurationVisibility));
    partial void OnProjectCompletionChanged(decimal value) => OnPropertyChanged(nameof(ProjectCompletionValue));
    partial void OnTaskCompletionChanged(decimal value) => OnPropertyChanged(nameof(TaskCompletionValue));
    partial void OnTaskBeginDateChanged(DateTimeOffset value) => OnPropertyChanged(nameof(TaskBeginDateDisplay));
    partial void OnTaskEndDateChanged(DateTimeOffset value) => OnPropertyChanged(nameof(TaskEndDateDisplay));
    partial void OnSelectedProjectChanged(ProjectListItemResponse? value)
    {
        if (value is not null)
            _ = LoadProjectAsync(value.ProjectId);
    }
    partial void OnSelectedTaskChanged(TaskListItemResponse? value)
    {
        if (value is not null)
            _ = LoadTaskAsync(value.TaskId);
    }

    [RelayCommand]
    public async Task LoadAsync() => await ExecuteAsync(async cancellationToken =>
    {
        await localStore.InitializeAsync(cancellationToken);
        try
        {
            var sync = await new OfflineSyncCoordinator(apiClient, localStore).SynchronizeAsync(cancellationToken);
            await LoadConfigurationAsync(cancellationToken);
            await LoadProjectsAsync(cancellationToken);
            StatusMessage = sync.Attempted == 0 ? "Synced." : $"Synced {sync.Acknowledged} pending change(s); {sync.Conflicts} need attention.";
        }
        catch (HttpRequestException)
        {
            if (session.EmployeeId.HasValue)
                Replace(Statuses, await localStore.GetCachedStatusesAsync(session.EmployeeId.Value, cancellationToken));
            await LoadCachedProjectsAsync(cancellationToken);
            StatusMessage = "Offline — showing cached authorized Projects. Pending changes stay on this device.";
        }
    });

    [RelayCommand]
    private async Task SearchAsync() => await ExecuteAsync(LoadProjectsAsync);

    [RelayCommand]
    private void NewProject()
    {
        SelectedProject = null;
        ProjectId = 0;
        ProjectRecordVersion = 0;
        ProjectName = string.Empty;
        ProjectDescription = string.Empty;
        ProjectManagerEmployeeId = Employees.FirstOrDefault()?.EmployeeId;
        CategoryId = Categories.FirstOrDefault()?.CategoryId;
        CurrencyCode = Currencies.FirstOrDefault()?.CurrencyCode ?? string.Empty;
        ProjectPriority = 2;
        ProjectStatusId = Statuses.FirstOrDefault()?.StatusId;
        ProjectBeginDate = Today;
        ProjectEndDate = Today;
        ProjectBudget = string.Empty;
        ProjectEffortBudget = string.Empty;
        ProjectLocation = string.Empty;
        ProjectCompletion = 0;
        ProjectIsArchived = false;
        Tasks.Clear();
        StatusMessage = "Creating a new Project.";
    }

    [RelayCommand]
    private async Task SaveProjectAsync() => await ExecuteAsync(async cancellationToken =>
    {
        EnsureAdministrator();
        var request = CreateProjectRequest();
        ProjectResponse response;
        if (ProjectId == 0)
        {
            response = await apiClient.CreateProjectAsync(request, cancellationToken);
        }
        else
        {
            response = await apiClient.UpdateProjectAsync(ProjectId, new UpdateProjectRequest
            {
                ProjectName = request.ProjectName, Description = request.Description, ProjectManagerEmployeeId = request.ProjectManagerEmployeeId,
                CategoryId = request.CategoryId, BeginDate = request.BeginDate, EndDate = request.EndDate, Budget = request.Budget,
                BudgetInDays = request.BudgetInDays, CurrencyCode = request.CurrencyCode, Priority = request.Priority,
                StatusId = request.StatusId, Location = request.Location, RecordVersion = ProjectRecordVersion
            }, cancellationToken);
        }
        await ApplyProjectAsync(response, cancellationToken);
        await LoadProjectsAsync(cancellationToken);
        StatusMessage = "Project saved to the server.";
    });

    [RelayCommand]
    private async Task ArchiveProjectAsync() => await SetProjectArchiveAsync(true);

    [RelayCommand]
    private async Task RestoreProjectAsync() => await SetProjectArchiveAsync(false);

    [RelayCommand]
    private async Task DeleteProjectAsync() => await ExecuteAsync(async cancellationToken =>
    {
        EnsureAdministrator();
        if (ProjectId == 0 || !ConfirmPermanentDeletion)
            throw new ApiException(400, "Select the permanent-delete confirmation checkbox before deleting a Project.");
        await apiClient.DeleteProjectAsync(ProjectId, ProjectRecordVersion, cancellationToken);
        NewProject();
        await LoadProjectsAsync(cancellationToken);
        StatusMessage = "Project permanently deleted.";
    });

    [RelayCommand]
    private void NewTask()
    {
        if (ProjectId == 0)
        {
            StatusMessage = "Save the Project before adding a Task.";
            return;
        }
        if (Employees.Count == 0 || Statuses.Count == 0)
        {
            StatusMessage = "Cannot add a Task because active Employees or Project/Task statuses did not load.";
            return;
        }
        SelectedTask = null;
        TaskDetails = null;
        TaskProjectName = ProjectName;
        TaskAssignedEmployeeName = string.Empty;
        TaskCreatedByEmployeeName = string.Empty;
        TaskCurrencyCode = CurrencyCode;
        TaskPriorityName = string.Empty;
        TaskStatusName = string.Empty;
        IsTaskDetailsMode = false;
        TaskId = 0;
        TaskRecordVersion = 0;
        TaskName = string.Empty;
        TaskDescription = string.Empty;
        AssignedEmployeeId = Employees.FirstOrDefault()?.EmployeeId;
        TaskBeginDate = ProjectBeginDate;
        TaskEndDate = ProjectEndDate;
        TaskCostInDays = string.Empty;
        TaskCost = string.Empty;
        TaskPriority = 2;
        TaskStatusId = Statuses.FirstOrDefault()?.StatusId;
        TaskCompletion = 0;
        TaskIsArchived = false;
        TaskDetails = null;
        IsTaskEditorOpen = true;
    }

    [RelayCommand]
    private async Task SaveTaskAsync() => await ExecuteAsync(async cancellationToken =>
    {
        if (TaskId == 0 && !IsAdministrator)
            throw new ApiException(403, "Only Administrators can create Tasks.");
        if (TaskId > 0 && !IsAdministrator)
        {
            try
            {
                var response = await apiClient.UpdateTaskStatusAsync(TaskId, new UpdateTaskStatusRequest { StatusId = TaskStatusId ?? throw new ApiException(400, "Select an active Task Status."), RecordVersion = TaskRecordVersion }, cancellationToken);
                await ApplyTaskAsync(response, cancellationToken);
            }
            catch (HttpRequestException)
            {
                var task = Tasks.FirstOrDefault(x => x.TaskId == TaskId) ?? throw new ApiException(404, "The Task is unavailable in the offline cache.");
                var status = Statuses.FirstOrDefault(x => x.StatusId == TaskStatusId) ?? throw new ApiException(400, "Select a valid cached status.");
                await localStore.QueueTaskStatusAsync(session.EmployeeId ?? 0, task, status, cancellationToken);
                TaskCompletion = status.CompletionPercentage;
                await LoadCachedTasksAsync(cancellationToken);
                StatusMessage = "Saved on this device — waiting to sync.";
                return;
            }
        }
        else
        {
            var request = CreateTaskRequest();
            TaskResponse response = TaskId == 0
                ? await apiClient.CreateTaskAsync(request, cancellationToken)
                : await apiClient.UpdateTaskAsync(TaskId, new UpdateTaskRequest
                {
                    TaskName = request.TaskName, Description = request.Description, ProjectId = request.ProjectId, AssignedEmployeeId = request.AssignedEmployeeId,
                    BeginDate = request.BeginDate, EndDate = request.EndDate, CostInDays = request.CostInDays, Cost = request.Cost,
                    Priority = request.Priority, StatusId = request.StatusId, RecordVersion = TaskRecordVersion
                }, cancellationToken);
            await ApplyTaskAsync(response, cancellationToken);
        }
        await LoadTasksAsync(cancellationToken);
        await LoadProjectsAsync(cancellationToken);
        StatusMessage = "Task saved to the server.";
    });

    [RelayCommand]
    private async Task ArchiveTaskAsync() => await SetTaskArchiveAsync(true);

    [RelayCommand]
    private async Task RestoreTaskAsync() => await SetTaskArchiveAsync(false);

    [RelayCommand]
    private async Task DeleteTaskAsync() => await ExecuteAsync(async cancellationToken =>
    {
        EnsureAdministrator();
        if (TaskId == 0 || !ConfirmPermanentDeletion)
            throw new ApiException(400, "Select the permanent-delete confirmation checkbox before deleting a Task.");
        await apiClient.DeleteTaskAsync(TaskId, TaskRecordVersion, cancellationToken);
        NewTask();
        await LoadTasksAsync(cancellationToken);
        await LoadProjectsAsync(cancellationToken);
        StatusMessage = "Task permanently deleted.";
    });

    [RelayCommand]
    private void CloseTaskEditor() => IsTaskEditorOpen = false;

    private async Task SetProjectArchiveAsync(bool archive) => await ExecuteAsync(async cancellationToken =>
    {
        EnsureAdministrator();
        if (ProjectId == 0)
            throw new ApiException(400, "Select a Project first.");
        var response = archive ? await apiClient.ArchiveProjectAsync(ProjectId, ProjectRecordVersion, cancellationToken) : await apiClient.RestoreProjectAsync(ProjectId, ProjectRecordVersion, cancellationToken);
        await ApplyProjectAsync(response, cancellationToken);
        await LoadProjectsAsync(cancellationToken);
        StatusMessage = archive ? "Project archived." : "Project restored.";
    });

    private async Task SetTaskArchiveAsync(bool archive) => await ExecuteAsync(async cancellationToken =>
    {
        EnsureAdministrator();
        if (TaskId == 0)
            throw new ApiException(400, "Select a Task first.");
        var response = archive ? await apiClient.ArchiveTaskAsync(TaskId, TaskRecordVersion, cancellationToken) : await apiClient.RestoreTaskAsync(TaskId, TaskRecordVersion, cancellationToken);
        await ApplyTaskAsync(response, cancellationToken);
        await LoadTasksAsync(cancellationToken);
        await LoadProjectsAsync(cancellationToken);
        StatusMessage = archive ? "Task archived." : "Task restored.";
    });

    private async Task LoadConfigurationAsync(CancellationToken cancellationToken)
    {
        var employees = await apiClient.GetActiveEmployeesAsync(cancellationToken);
        var categories = await apiClient.GetCategoriesAsync(cancellationToken);
        var statuses = await apiClient.GetStatusesAsync(cancellationToken);
        var currencies = await apiClient.GetCurrenciesAsync(cancellationToken);
        var priorities = await apiClient.GetPrioritiesAsync(false, cancellationToken);
        Replace(Employees, employees);
        Replace(Categories, categories);
        Replace(Statuses, statuses);
        Replace(Currencies, currencies);
        Replace(Priorities, priorities.Select(priority => new PriorityOption(priority.PriorityId, priority.PriorityName)));
        if (session.EmployeeId.HasValue)
            await localStore.CacheStatusesAsync(session.EmployeeId.Value, statuses, cancellationToken);
    }

    private async Task LoadProjectsAsync(CancellationToken cancellationToken)
    {
        var selectedProjectId = SelectedProject?.ProjectId ?? (ProjectId > 0 ? ProjectId : null);
        var page = await apiClient.GetProjectsAsync(SearchText, IncludeArchived, cancellationToken);
        Replace(Projects, page.Items);
        if (session.EmployeeId.HasValue)
            await localStore.CacheProjectsAsync(session.EmployeeId.Value, page.Items, cancellationToken);
        if (selectedProjectId.HasValue)
        {
            SelectedProject = Projects.FirstOrDefault(item => item.ProjectId == selectedProjectId.Value);
            if (SelectedProject is null)
                NewProject();
        }
        else if (SelectedProject is not null)
        {
            SelectedProject = null;
            NewProject();
        }
    }

    private async Task LoadProjectAsync(int projectId)
    {
        await ExecuteAsync(async cancellationToken =>
        {
            try
            {
                var project = await apiClient.GetProjectAsync(projectId, cancellationToken);
                await ApplyProjectAsync(project, cancellationToken);
            }
            catch (HttpRequestException)
            {
                var cached = Projects.FirstOrDefault(item => item.ProjectId == projectId) ?? throw new ApiException(404, "The Project is unavailable in the offline cache.");
                ApplyCachedProject(cached);
                await LoadCachedTasksAsync(cancellationToken);
                StatusMessage = "Offline — showing cached Project and Tasks.";
            }
        });
    }

    private async Task ApplyProjectAsync(ProjectResponse project, CancellationToken cancellationToken)
    {
        ProjectId = project.ProjectId;
        ProjectRecordVersion = project.RecordVersion;
        ProjectName = project.ProjectName;
        ProjectDescription = project.Description ?? string.Empty;
        ProjectManagerEmployeeId = project.ProjectManagerEmployeeId;
        CategoryId = project.CategoryId;
        ProjectBeginDate = project.BeginDate is null ? Today : new DateTimeOffset(project.BeginDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        ProjectEndDate = project.EndDate is null ? Today : new DateTimeOffset(project.EndDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        ProjectBudget = project.Budget?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        ProjectEffortBudget = project.BudgetInDays?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        CurrencyCode = project.CurrencyCode ?? string.Empty;
        ProjectPriority = project.Priority;
        ProjectStatusId = project.StatusId;
        ProjectCompletion = project.PercentageOfCompletion;
        ProjectLocation = project.Location ?? string.Empty;
        ProjectIsArchived = project.IsArchived;
        await LoadTasksAsync(cancellationToken);
    }

    private async Task LoadTasksAsync(CancellationToken cancellationToken)
    {
        if (ProjectId == 0)
        {
            Tasks.Clear();
            return;
        }
        var selectedTaskId = SelectedTask?.TaskId ?? (TaskId > 0 ? TaskId : null);
        var tasks = await apiClient.GetProjectTasksAsync(ProjectId, IncludeArchived, cancellationToken);
        Replace(Tasks, tasks);
        if (session.EmployeeId.HasValue)
            await localStore.CacheTasksAsync(session.EmployeeId.Value, ProjectId, tasks, cancellationToken);
        if (selectedTaskId.HasValue)
        {
            SelectedTask = Tasks.FirstOrDefault(task => task.TaskId == selectedTaskId.Value);
            if (SelectedTask is null && !Tasks.Any(task => task.TaskId == TaskId))
                IsTaskEditorOpen = false;
        }
    }

    private async Task LoadTaskAsync(int taskId, bool openEditor = false)
    {
        await ExecuteAsync(async cancellationToken =>
        {
            try
            {
                var task = await apiClient.GetTaskAsync(taskId, cancellationToken);
                await ApplyTaskAsync(task, cancellationToken);
                TaskDetails = task;
                IsTaskDetailsMode = !openEditor;
            }
            catch (HttpRequestException)
            {
                var cached = Tasks.FirstOrDefault(item => item.TaskId == taskId) ?? throw new ApiException(404, "The Task is unavailable in the offline cache.");
                ApplyCachedTask(cached);
                IsTaskDetailsMode = !openEditor;
                StatusMessage = "Offline — task status can be saved on this device.";
            }
        });
    }

    public Task ShowTaskDetailsAsync(TaskListItemResponse task) => LoadTaskAsync(task.TaskId);

    public Task EditTaskAsync(TaskListItemResponse task) => LoadTaskAsync(task.TaskId, openEditor: true);

    public void EnterTaskEditMode()
    {
        IsTaskDetailsMode = false;
        ConfirmPermanentDeletion = false;
    }

    private void ApplyCachedProject(ProjectListItemResponse project)
    {
        ProjectId = project.ProjectId;
        ProjectRecordVersion = project.RecordVersion;
        ProjectName = project.ProjectName;
        CurrencyCode = project.CurrencyCode ?? string.Empty;
        ProjectPriority = project.Priority;
        ProjectStatusId = project.StatusId;
        ProjectCompletion = project.PercentageOfCompletion;
        ProjectIsArchived = project.IsArchived;
    }

    private void ApplyCachedTask(TaskListItemResponse task)
    {
        TaskDetails = null;
        TaskProjectName = ProjectName;
        TaskAssignedEmployeeName = task.AssignedEmployeeName;
        TaskCreatedByEmployeeName = string.Empty;
        TaskCurrencyCode = task.CurrencyCode ?? string.Empty;
        TaskPriorityName = Priorities.FirstOrDefault(priority => priority.Value == task.Priority)?.Name ?? task.Priority.ToString(System.Globalization.CultureInfo.InvariantCulture);
        TaskStatusName = task.StatusName;
        TaskId = task.TaskId;
        TaskRecordVersion = task.RecordVersion;
        TaskName = task.TaskName;
        AssignedEmployeeId = task.AssignedEmployeeId;
        TaskBeginDate = task.BeginDate is null ? ProjectBeginDate : new DateTimeOffset(task.BeginDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        TaskEndDate = task.EndDate is null ? ProjectEndDate : new DateTimeOffset(task.EndDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        TaskCostInDays = task.CostInDays?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        TaskCost = task.Cost?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        TaskPriority = task.Priority;
        TaskStatusId = task.StatusId;
        TaskCompletion = task.CompletionPercentage;
        TaskIsArchived = task.IsArchived;
        IsTaskEditorOpen = true;
    }

    private async Task LoadCachedProjectsAsync(CancellationToken cancellationToken)
    {
        if (!session.EmployeeId.HasValue)
            throw new ApiException(401, "Sign in is required.");
        Replace(Projects, await localStore.GetCachedProjectsAsync(session.EmployeeId.Value, IncludeArchived, cancellationToken));
    }

    private async Task LoadCachedTasksAsync(CancellationToken cancellationToken)
    {
        if (!session.EmployeeId.HasValue || ProjectId == 0)
            return;
        Replace(Tasks, await localStore.GetCachedTasksAsync(session.EmployeeId.Value, ProjectId, IncludeArchived, cancellationToken));
    }

    private Task ApplyTaskAsync(TaskResponse task, CancellationToken cancellationToken)
    {
        TaskDetails = task;
        TaskProjectName = task.ProjectName;
        TaskAssignedEmployeeName = task.AssignedEmployeeName;
        TaskCreatedByEmployeeName = task.CreatedByEmployeeName;
        TaskCurrencyCode = task.CurrencyCode ?? string.Empty;
        TaskPriorityName = Priorities.FirstOrDefault(priority => priority.Value == task.Priority)?.Name ?? task.Priority.ToString(System.Globalization.CultureInfo.InvariantCulture);
        TaskStatusName = task.StatusName;
        TaskId = task.TaskId;
        TaskRecordVersion = task.RecordVersion;
        TaskName = task.TaskName;
        TaskDescription = task.Description ?? string.Empty;
        AssignedEmployeeId = task.AssignedEmployeeId;
        TaskBeginDate = task.BeginDate is null ? ProjectBeginDate : new DateTimeOffset(task.BeginDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        TaskEndDate = task.EndDate is null ? ProjectEndDate : new DateTimeOffset(task.EndDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        TaskCostInDays = task.CostInDays?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        TaskCost = task.Cost?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        TaskPriority = task.Priority;
        TaskStatusId = task.StatusId;
        TaskCompletion = task.CompletionPercentage;
        TaskIsArchived = task.IsArchived;
        IsTaskEditorOpen = true;
        return Task.CompletedTask;
    }

    private CreateProjectRequest CreateProjectRequest()
    {
        ValidateProjectLookups();
        return new CreateProjectRequest
        {
            ProjectName = ProjectName,
            Description = string.IsNullOrWhiteSpace(ProjectDescription) ? null : ProjectDescription,
            ProjectManagerEmployeeId = ProjectManagerEmployeeId ?? throw new ApiException(400, "Select an active Project Manager."),
            CategoryId = CategoryId ?? throw new ApiException(400, "Select an active Project Category."),
            BeginDate = DateOnly.FromDateTime(ProjectBeginDate.DateTime),
            EndDate = DateOnly.FromDateTime(ProjectEndDate.DateTime),
            Budget = ParseMoney(ProjectBudget, "Project budget"),
            BudgetInDays = ParseMoney(ProjectEffortBudget, "Estimated effort budget"),
            CurrencyCode = CurrencyCode,
            Priority = ProjectPriority ?? throw new ApiException(400, "Select an active Project Priority."),
            StatusId = ProjectStatusId ?? throw new ApiException(400, "Select an active Project Status."),
            Location = string.IsNullOrWhiteSpace(ProjectLocation) ? null : ProjectLocation
        };
    }

    private CreateTaskRequest CreateTaskRequest()
    {
        ValidateTaskLookups();
        return new CreateTaskRequest
        {
            TaskName = TaskName,
            Description = string.IsNullOrWhiteSpace(TaskDescription) ? null : TaskDescription,
            ProjectId = ProjectId,
            AssignedEmployeeId = AssignedEmployeeId ?? throw new ApiException(400, "Select an active Assigned Employee."),
            BeginDate = DateOnly.FromDateTime(TaskBeginDate.DateTime),
            EndDate = DateOnly.FromDateTime(TaskEndDate.DateTime),
            CostInDays = ParseMoney(TaskCostInDays, "Cost in days"),
            Cost = ParseMoney(TaskCost, "Cost"),
            Priority = TaskPriority ?? throw new ApiException(400, "Select an active Task Priority."),
            StatusId = TaskStatusId ?? throw new ApiException(400, "Select an active Task Status.")
        };
    }

    private void ValidateProjectLookups()
    {
        if (ProjectManagerEmployeeId is null || !Employees.Any(employee => employee.EmployeeId == ProjectManagerEmployeeId && employee.IsEnabled))
            throw new ApiException(400, "Select an active Project Manager.");
        if (CategoryId is null || !Categories.Any(category => category.CategoryId == CategoryId && category.IsActive))
            throw new ApiException(400, "Select an active Project Category. This legacy Project has no saved Category assignment.");
        if (!Currencies.Any(currency => string.Equals(currency.CurrencyCode, CurrencyCode, StringComparison.OrdinalIgnoreCase) && currency.IsActive))
            throw new ApiException(400, "Select an active Project Currency. This legacy Project has no saved Currency assignment.");
        if (ProjectPriority is null || !Priorities.Any(priority => priority.Value == ProjectPriority))
            throw new ApiException(400, "Select an active Project Priority.");
        if (ProjectStatusId is null || !Statuses.Any(status => status.StatusId == ProjectStatusId && status.IsActive))
            throw new ApiException(400, "Select an active Project Status.");
    }

    private void ValidateTaskLookups()
    {
        if (AssignedEmployeeId is null || !Employees.Any(employee => employee.EmployeeId == AssignedEmployeeId && employee.IsEnabled))
            throw new ApiException(400, "Select an active Assigned Employee.");
        if (TaskPriority is null || !Priorities.Any(priority => priority.Value == TaskPriority))
            throw new ApiException(400, "Select an active Task Priority.");
        if (TaskStatusId is null || !Statuses.Any(status => status.StatusId == TaskStatusId && status.IsActive))
            throw new ApiException(400, "Select an active Task Status.");
    }

    private static decimal? ParseMoney(string input, string field)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;
        if (!decimal.TryParse(input, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var result) || result < 0)
            throw new ApiException(400, $"{field} must be a non-negative number.");
        return result;
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
            target.Add(value);
    }

    private void EnsureAdministrator()
    {
        if (!IsAdministrator)
            throw new ApiException(403, "Administrator permission is required.");
    }

    private async Task ExecuteAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try { await action(CancellationToken.None); }
        catch (ApiException exception) { StatusMessage = exception.Message; }
        catch (HttpRequestException) { StatusMessage = "The API is unreachable. Your pending offline changes remain on this device."; }
        catch (OperationCanceledException) { StatusMessage = "The request timed out. Your pending offline changes remain on this device."; }
        catch (Exception exception)
        {
            Desktop.DesktopDiagnostics.Write(exception, "Project and Task workspace");
            StatusMessage = "The workspace operation failed. Check the local diagnostic log.";
        }
        finally { IsBusy = false; }
    }

    private static DateTimeOffset Today => new(DateTime.Today);
}

/// <summary>Accessible priority selector item.</summary>
public sealed record PriorityOption(int Value, string Name);
