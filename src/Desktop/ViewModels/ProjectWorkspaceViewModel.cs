using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Xaml;
using ProjectManagement.Contracts.Authentication;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Infrastructure.Http;
using ProjectManagement.Infrastructure.Local;
using ProjectManagement.Infrastructure.Sync;

namespace Desktop.ViewModels;

/// <summary>MVVM state for the Project form, reusable Task grid, and Task details editor.</summary>
public partial class ProjectWorkspaceViewModel : ObservableObject, IRecipient<ManagementDataChangedMessage>
{
    private readonly ProjectManagementApiClient apiClient;
    private readonly ApiSession session;
    private readonly SqliteLocalStore localStore;
    private int? _loadedCategoryId;
    private string? _loadedCurrencyCode;
    private int? _loadedProjectPriority;
    private int? _loadedTaskPriority;
    private int? _loadedProjectStatus;
    private int? _loadedTaskStatus;
    private int? _pendingProjectSelectionId;
    private bool _projectSelectionLoadRunning;
    private bool _isReplacingProjectItems;
    private readonly HashSet<string> _pendingDataRefreshes = [];

    public ProjectWorkspaceViewModel(ProjectManagementApiClient apiClient, ApiSession session, SqliteLocalStore localStore)
    {
        this.apiClient = apiClient;
        this.session = session;
        this.localStore = localStore;
        WeakReferenceMessenger.Default.Register(this);
    }
    public ObservableCollection<ProjectListItemResponse> Projects { get; } = [];
    public ObservableCollection<TaskListItemResponse> Tasks { get; } = [];
    public ObservableCollection<EmployeeResponse> Employees { get; } = [];
    public ObservableCollection<ProjectCategoryResponse> Categories { get; } = [];
    public ObservableCollection<ProjectTaskStatusResponse> Statuses { get; } = [];
    public ObservableCollection<CurrencyResponse> Currencies { get; } = [];
    public ObservableCollection<PriorityOption> Priorities { get; } = [];
    public IReadOnlyList<int> PageSizes { get; } = [10, 25, 50, 100];
    public ObservableCollection<FilterConditionEditor> ProjectFilters { get; } = [];
    public ObservableCollection<FilterConditionEditor> TaskFilters { get; } = [];
    public IReadOnlyList<string> FilterLogicOptions { get; } = ["AND", "OR"];

    [ObservableProperty] public partial ProjectListItemResponse? SelectedProject { get; set; }
    [ObservableProperty] public partial TaskListItemResponse? SelectedTask { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial string TaskSearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial string ProjectFilterLogic { get; set; } = "AND";
    [ObservableProperty] public partial string TaskFilterLogic { get; set; } = "AND";
    [ObservableProperty] public partial int ProjectPage { get; set; } = 1;
    [ObservableProperty] public partial int ProjectPageSize { get; set; } = 25;
    [ObservableProperty] public partial int ProjectTotalCount { get; set; }
    [ObservableProperty] public partial int TaskPage { get; set; } = 1;
    [ObservableProperty] public partial int TaskPageSize { get; set; } = 25;
    [ObservableProperty] public partial int TaskTotalCount { get; set; }
    [ObservableProperty] public partial bool IncludeArchived { get; set; }
    [ObservableProperty] public partial bool IncludeArchivedTasks { get; set; }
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
    [ObservableProperty] public partial int? ProjectPriority { get; set; }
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
    [ObservableProperty] public partial int? TaskPriority { get; set; }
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
    public string TaskCostHeader => string.IsNullOrWhiteSpace(CurrencyCode) ? "Cost (Project Currency)" : $"Cost ({CurrencyCode})";
    public string TaskBeginDateDisplay => TaskBeginDate.ToString("dd MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    public string TaskEndDateDisplay => TaskEndDate.ToString("dd MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    public string TaskDetailsBeginDate => TaskDetails?.BeginDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
        ?? CurrentTaskSummary?.BeginDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? "Not set";
    public string TaskDetailsEndDate => TaskDetails?.EndDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
        ?? CurrentTaskSummary?.EndDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? "Not set";
    public string TaskDetailsDescription => string.IsNullOrWhiteSpace(TaskDetails?.Description) ? "Not set" : TaskDetails.Description;
    public string TaskDetailsCostInDays => (TaskDetails?.CostInDays ?? CurrentTaskSummary?.CostInDays)?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "Not set";
    public string TaskDetailsCost
    {
        get
        {
            var currency = TaskDetails?.CurrencyCode ?? CurrentTaskSummary?.CurrencyCode;
            var cost = TaskDetails?.Cost ?? CurrentTaskSummary?.Cost;
            return cost is null ? "Not set" : $"{currency ?? "Not set"}: {cost.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}";
        }
    }
    public string TaskDetailsCompletion => TaskDetails?.CompletionPercentage is { } completion
        ? $"{completion.ToString(System.Globalization.CultureInfo.InvariantCulture)}%"
        : CurrentTaskSummary?.CompletionPercentage is { } cachedCompletion
            ? $"{cachedCompletion.ToString(System.Globalization.CultureInfo.InvariantCulture)}%" : "Not set";
    public string TaskDetailsCreatedBy => string.IsNullOrWhiteSpace(TaskDetails?.CreatedByEmployeeName) ? "Not set" : TaskDetails.CreatedByEmployeeName;
    private TaskListItemResponse? CurrentTaskSummary => Tasks.FirstOrDefault(task => task.TaskId == TaskId);
    public Visibility BusyVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ProjectActionVisibility => ProjectId > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ArchiveProjectVisibility => ProjectId > 0 && !ProjectIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility RestoreProjectVisibility => ProjectId > 0 && ProjectIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ArchiveTaskVisibility => TaskId > 0 && !TaskIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility RestoreTaskVisibility => TaskId > 0 && TaskIsArchived ? Visibility.Visible : Visibility.Collapsed;
    public Visibility MissingProjectConfigurationVisibility => ProjectId > 0 && (CategoryId is null or <= 0 || string.IsNullOrWhiteSpace(CurrencyCode)) ? Visibility.Visible : Visibility.Collapsed;
    public double ProjectCompletionValue => (double)ProjectCompletion;
    public double TaskCompletionValue => (double)TaskCompletion;
    public int ProjectPageCount => Math.Max(1, (int)Math.Ceiling((double)ProjectTotalCount / ProjectPageSize));
    public int TaskPageCount => Math.Max(1, (int)Math.Ceiling((double)TaskTotalCount / TaskPageSize));
    public string ProjectPageSummary => $"Page {ProjectPage} of {ProjectPageCount} ({ProjectTotalCount} projects)";
    public bool CanGoToFirstProjectPage => ProjectPage > 1;
    public bool CanGoToPreviousProjectPage => ProjectPage > 1;
    public bool CanGoToNextProjectPage => ProjectPage < ProjectPageCount;
    public bool CanGoToLastProjectPage => ProjectPage < ProjectPageCount;
    public string TaskPageSummary => $"Page {TaskPage} of {TaskPageCount} ({TaskTotalCount} tasks)";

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
        NotifyTaskDetailsChanged();
    }
    partial void OnTaskIsArchivedChanged(bool value)
    {
        OnPropertyChanged(nameof(ArchiveTaskVisibility));
        OnPropertyChanged(nameof(RestoreTaskVisibility));
    }
    partial void OnCategoryIdChanged(int? value) => OnPropertyChanged(nameof(MissingProjectConfigurationVisibility));
    partial void OnCurrencyCodeChanged(string value) { OnPropertyChanged(nameof(MissingProjectConfigurationVisibility)); OnPropertyChanged(nameof(TaskCostHeader)); }
    partial void OnProjectCompletionChanged(decimal value) => OnPropertyChanged(nameof(ProjectCompletionValue));
    partial void OnTaskCompletionChanged(decimal value) => OnPropertyChanged(nameof(TaskCompletionValue));
    partial void OnProjectPageChanged(int value) { OnPropertyChanged(nameof(ProjectPageSummary)); NotifyProjectPagingChanged(); }
    partial void OnProjectTotalCountChanged(int value) { OnPropertyChanged(nameof(ProjectPageCount)); OnPropertyChanged(nameof(ProjectPageSummary)); NotifyProjectPagingChanged(); }
    partial void OnProjectPageSizeChanged(int value) { OnPropertyChanged(nameof(ProjectPageCount)); OnPropertyChanged(nameof(ProjectPageSummary)); NotifyProjectPagingChanged(); }
    private void NotifyProjectPagingChanged()
    {
        OnPropertyChanged(nameof(CanGoToFirstProjectPage));
        OnPropertyChanged(nameof(CanGoToPreviousProjectPage));
        OnPropertyChanged(nameof(CanGoToNextProjectPage));
        OnPropertyChanged(nameof(CanGoToLastProjectPage));
    }
    partial void OnTaskPageChanged(int value) => OnPropertyChanged(nameof(TaskPageSummary));
    partial void OnTaskTotalCountChanged(int value) { OnPropertyChanged(nameof(TaskPageCount)); OnPropertyChanged(nameof(TaskPageSummary)); }
    partial void OnTaskPageSizeChanged(int value) { OnPropertyChanged(nameof(TaskPageCount)); OnPropertyChanged(nameof(TaskPageSummary)); }
    partial void OnTaskBeginDateChanged(DateTimeOffset value) => OnPropertyChanged(nameof(TaskBeginDateDisplay));
    partial void OnTaskEndDateChanged(DateTimeOffset value) => OnPropertyChanged(nameof(TaskEndDateDisplay));
    partial void OnTaskDetailsChanged(TaskResponse? value)
    {
        NotifyTaskDetailsChanged();
    }
    private void NotifyTaskDetailsChanged()
    {
        OnPropertyChanged(nameof(TaskDetailsBeginDate));
        OnPropertyChanged(nameof(TaskDetailsEndDate));
        OnPropertyChanged(nameof(TaskDetailsDescription));
        OnPropertyChanged(nameof(TaskDetailsCostInDays));
        OnPropertyChanged(nameof(TaskDetailsCost));
        OnPropertyChanged(nameof(TaskDetailsCompletion));
        OnPropertyChanged(nameof(TaskDetailsCreatedBy));
    }
    partial void OnIncludeArchivedTasksChanged(bool value) => _ = RefreshTasksAsync();
    partial void OnSelectedProjectChanged(ProjectListItemResponse? value)
    {
        if (value is not null && !_isReplacingProjectItems)
        {
            _pendingProjectSelectionId = value.ProjectId;
            _ = DrainProjectSelectionLoadsAsync();
        }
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
            // Load projects independently so a failed optional lookup (for example, an
            // unavailable priority table) cannot make the entire Projects list appear empty.
            try { await LoadProjectsAsync(cancellationToken); }
            catch (ApiException exception) { StatusMessage = $"Projects: {exception.Message}"; }
            catch (HttpRequestException exception) { StatusMessage = $"Projects: {exception.Message}"; }
            await LoadConfigurationAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(StatusMessage) || StatusMessage == "Synced.")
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
    private async Task SearchAsync() => await ExecuteAsync(async ct => { ProjectPage = 1; await LoadProjectsAsync(ct); });

    [RelayCommand]
    private async Task SearchTasksAsync() => await ExecuteAsync(async ct => { TaskPage = 1; await LoadTasksAsync(ct); });

    [RelayCommand]
    private void AddProjectFilter() => ProjectFilters.Add(new FilterConditionEditor(FilterConditionEditor.ProjectFields, GetProjectFilterOptions));
    [RelayCommand]
    private void RemoveProjectFilter(FilterConditionEditor? filter) { if (filter is not null) ProjectFilters.Remove(filter); }
    [RelayCommand]
    private async Task ApplyProjectFiltersAsync() => await ExecuteAsync(async ct => { if (ProjectFilters.Any(f => !f.HasValue)) { StatusMessage = "Complete each Project filter condition before applying filters."; return; } ProjectPage = 1; await LoadProjectsAsync(ct); });
    [RelayCommand]
    private async Task ClearProjectFiltersAsync() => await ExecuteAsync(async ct => { ProjectFilters.Clear(); ProjectFilterLogic = "AND"; ProjectPage = 1; await LoadProjectsAsync(ct); });
    [RelayCommand]
    private void AddTaskFilter() => TaskFilters.Add(new FilterConditionEditor(FilterConditionEditor.TaskFields, GetTaskFilterOptions));

    private FilterLookupOption[] GetProjectFilterOptions(string field) => field switch
    {
        "ProjectManager" => Employees.Select(x => new FilterLookupOption(x.EmployeeId.ToString(CultureInfo.InvariantCulture), x.DisplayName)).ToArray(),
        "Category" => Categories.Select(x => new FilterLookupOption(x.CategoryId.ToString(CultureInfo.InvariantCulture), x.CategoryName)).ToArray(),
        "CurrencyCode" => Currencies.Select(x => new FilterLookupOption(x.CurrencyCode, x.CurrencyCode)).ToArray(),
        "Priority" => Priorities.Select(x => new FilterLookupOption(x.Value.ToString(CultureInfo.InvariantCulture), x.Name)).ToArray(),
        "Status" => Statuses.Select(x => new FilterLookupOption(x.StatusId.ToString(CultureInfo.InvariantCulture), x.StatusName)).ToArray(),
        _ => []
    };

    private FilterLookupOption[] GetTaskFilterOptions(string field) => field switch
    {
        "AssignedEmployee" => Employees.Select(x => new FilterLookupOption(x.EmployeeId.ToString(CultureInfo.InvariantCulture), x.DisplayName)).ToArray(),
        "Priority" => Priorities.Select(x => new FilterLookupOption(x.Value.ToString(CultureInfo.InvariantCulture), x.Name)).ToArray(),
        "Status" => Statuses.Select(x => new FilterLookupOption(x.StatusId.ToString(CultureInfo.InvariantCulture), x.StatusName)).ToArray(),
        _ => []
    };
    [RelayCommand]
    private void RemoveTaskFilter(FilterConditionEditor? filter) { if (filter is not null) TaskFilters.Remove(filter); }
    [RelayCommand]
    private async Task ApplyTaskFiltersAsync() => await ExecuteAsync(async ct => { if (TaskFilters.Any(f => !f.HasValue)) { StatusMessage = "Complete each Task filter condition before applying filters."; return; } TaskPage = 1; await LoadTasksAsync(ct); });
    [RelayCommand]
    private async Task ClearTaskFiltersAsync() => await ExecuteAsync(async ct => { TaskFilters.Clear(); TaskFilterLogic = "AND"; TaskPage = 1; await LoadTasksAsync(ct); });

    [RelayCommand]
    private async Task PreviousProjectPageAsync() => await ExecuteAsync(async ct => { if (ProjectPage > 1) { ProjectPage--; await LoadProjectsAsync(ct); } });

    [RelayCommand]
    private async Task FirstProjectPageAsync() => await ExecuteAsync(async ct => { if (ProjectPage > 1) { ProjectPage = 1; await LoadProjectsAsync(ct); } });
    [RelayCommand]
    private async Task NextProjectPageAsync() => await ExecuteAsync(async ct => { if (ProjectPage < ProjectPageCount) { ProjectPage++; await LoadProjectsAsync(ct); } });

    [RelayCommand]
    private async Task LastProjectPageAsync() => await ExecuteAsync(async ct => { if (ProjectPage < ProjectPageCount) { ProjectPage = ProjectPageCount; await LoadProjectsAsync(ct); } });
    [RelayCommand]
    private async Task PreviousTaskPageAsync() => await ExecuteAsync(async ct => { if (TaskPage > 1) { TaskPage--; await LoadTasksAsync(ct); } });
    [RelayCommand]
    private async Task NextTaskPageAsync() => await ExecuteAsync(async ct => { if (TaskPage < TaskPageCount) { TaskPage++; await LoadTasksAsync(ct); } });

    [RelayCommand]
    public async Task RefreshTasksAsync() => await ExecuteAsync(LoadTasksAsync);

    public Task RefreshAsync() => LoadAsync();

    public void Receive(ManagementDataChangedMessage message)
    {
        if (ReferenceEquals(message.Source, this))
            return;
        if (IsBusy)
        {
            _pendingDataRefreshes.Add(message.Value);
            return;
        }
        if (message.Value is "Employees" or "Configuration")
            _ = RefreshChangedDataAsync([message.Value]);
        else if (message.Value is "Projects" or "Tasks")
            _ = RefreshChangedDataAsync([message.Value]);
    }

    private Task RefreshChangedDataAsync(IEnumerable<string> changes) => ExecuteAsync(async cancellationToken =>
    {
        var changed = changes.ToHashSet(StringComparer.Ordinal);
        if (changed.Contains("Employees") || changed.Contains("Configuration"))
            await LoadConfigurationAsync(cancellationToken);
        await LoadProjectsAsync(cancellationToken);
    });

    [RelayCommand]
    private void NewProject()
    {
        SelectedProject = null;
        ProjectId = 0;
        ProjectRecordVersion = 0;
        ProjectName = string.Empty;
        ProjectDescription = string.Empty;
        ProjectManagerEmployeeId = Employees.FirstOrDefault()?.EmployeeId;
        CategoryId = Categories.FirstOrDefault(category => category.IsActive)?.CategoryId;
        CurrencyCode = Currencies.FirstOrDefault(currency => currency.IsActive)?.CurrencyCode ?? string.Empty;
        ProjectPriority = DefaultPriorityId;
        ProjectStatusId = Statuses.FirstOrDefault(status => status.IsActive)?.StatusId;
        ProjectBeginDate = Today;
        ProjectEndDate = Today;
        ProjectBudget = string.Empty;
        ProjectEffortBudget = string.Empty;
        ProjectLocation = string.Empty;
        ProjectCompletion = 0;
        ProjectIsArchived = false;
        _loadedCategoryId = null;
        _loadedCurrencyCode = null;
        _loadedProjectPriority = null;
        _loadedProjectStatus = null;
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
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Projects"));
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
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Projects"));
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
        TaskPriority = DefaultPriorityId;
        TaskStatusId = Statuses.FirstOrDefault(status => status.IsActive)?.StatusId;
        TaskCompletion = 0;
        TaskIsArchived = false;
        _loadedTaskPriority = null;
        _loadedTaskStatus = null;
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
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Tasks"));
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
        if (TaskId == 0)
            throw new ApiException(400, "Select a Task first.");
        await apiClient.DeleteTaskAsync(TaskId, TaskRecordVersion, cancellationToken);
        NewTask();
        await LoadTasksAsync(cancellationToken);
        await LoadProjectsAsync(cancellationToken);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Tasks"));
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
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Projects"));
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
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Tasks"));
    });

    private async Task LoadConfigurationAsync(CancellationToken cancellationToken)
    {
        var failures = new List<string>();
        try { Replace(Employees, await apiClient.GetActiveEmployeesAsync(cancellationToken)); }
        catch (Exception ex) when (ex is ApiException or HttpRequestException) { failures.Add($"Employees: {ex.Message}"); }
        try { Replace(Categories, await apiClient.GetCategoriesAsync(includeInactive: true, cancellationToken)); }
        catch (Exception ex) when (ex is ApiException or HttpRequestException) { failures.Add($"Categories: {ex.Message}"); }
        try { Replace(Statuses, await apiClient.GetStatusesAsync(includeInactive: true, cancellationToken)); }
        catch (Exception ex) when (ex is ApiException or HttpRequestException) { failures.Add($"Statuses: {ex.Message}"); }
        try { Replace(Currencies, await apiClient.GetCurrenciesAsync(includeInactive: true, cancellationToken)); }
        catch (Exception ex) when (ex is ApiException or HttpRequestException) { failures.Add($"Currencies: {ex.Message}"); }
        try
        {
            var priorities = await apiClient.GetPrioritiesAsync(includeInactive: true, cancellationToken);
            Replace(Priorities, priorities.Select(priority => new PriorityOption(priority.PriorityId, priority.PriorityName, priority.IsActive)));
            if (priorities.Count == 0) failures.Add("Priorities: project_task_priorities returned no records.");
        }
        catch (Exception ex) when (ex is ApiException or HttpRequestException) { failures.Add($"Priorities: {ex.Message}"); }
        if (session.EmployeeId.HasValue)
            await localStore.CacheStatusesAsync(session.EmployeeId.Value, await apiClient.GetStatusesAsync(cancellationToken), cancellationToken);
        if (failures.Count > 0) StatusMessage = string.Join(" ", failures);
    }

    private async Task LoadProjectsAsync(CancellationToken cancellationToken)
    {
        var selectedProjectId = SelectedProject?.ProjectId ?? (ProjectId > 0 ? ProjectId : null);
        var filters = ProjectFilters.Where(f => f.HasValue).Select(f => f.ToContract()).ToArray();
        var page = await apiClient.GetProjectsPageAsync(ProjectPage, ProjectPageSize, SearchText, IncludeArchived, cancellationToken, filters, ProjectFilterLogic);
        ProjectTotalCount = page.TotalCount;
        if (ProjectPage > ProjectPageCount)
        {
            ProjectPage = ProjectPageCount;
            page = await apiClient.GetProjectsPageAsync(ProjectPage, ProjectPageSize, SearchText, IncludeArchived, cancellationToken, filters, ProjectFilterLogic);
        }
        _isReplacingProjectItems = true;
        try
        {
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
        finally
        {
            _isReplacingProjectItems = false;
        }
        if (selectedProjectId is { } projectId && SelectedProject?.ProjectId == projectId && ProjectId == projectId)
            await ApplyProjectAsync(await apiClient.GetProjectAsync(projectId, cancellationToken), cancellationToken);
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
        _loadedCategoryId = project.CategoryId;
        ProjectBeginDate = project.BeginDate is null ? Today : new DateTimeOffset(project.BeginDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        ProjectEndDate = project.EndDate is null ? Today : new DateTimeOffset(project.EndDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        ProjectBudget = project.Budget?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        ProjectEffortBudget = project.BudgetInDays?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        CurrencyCode = project.CurrencyCode ?? string.Empty;
        _loadedCurrencyCode = project.CurrencyCode;
        ProjectPriority = project.Priority;
        _loadedProjectPriority = project.Priority;
        ProjectStatusId = project.StatusId;
        _loadedProjectStatus = project.StatusId;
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
        var filters = TaskFilters.Where(f => f.HasValue).Select(f => f.ToContract()).ToArray();
        var page = await apiClient.GetTasksPageAsync(TaskPage, TaskPageSize, TaskSearchText, ProjectId, IncludeArchivedTasks, cancellationToken, filters, TaskFilterLogic);
        TaskTotalCount = page.TotalCount;
        if (TaskPage > TaskPageCount)
        {
            TaskPage = TaskPageCount;
            page = await apiClient.GetTasksPageAsync(TaskPage, TaskPageSize, TaskSearchText, ProjectId, IncludeArchivedTasks, cancellationToken, filters, TaskFilterLogic);
        }
        var tasks = page.Items;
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
        _loadedProjectPriority = project.Priority;
        ProjectStatusId = project.StatusId;
        _loadedProjectStatus = project.StatusId;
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
        _loadedTaskPriority = task.Priority;
        TaskStatusId = task.StatusId;
        _loadedTaskStatus = task.StatusId;
        TaskCompletion = task.CompletionPercentage;
        TaskIsArchived = task.IsArchived;
        NotifyTaskDetailsChanged();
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
        Replace(Tasks, await localStore.GetCachedTasksAsync(session.EmployeeId.Value, ProjectId, IncludeArchivedTasks, cancellationToken));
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
        _loadedTaskPriority = task.Priority;
        TaskStatusId = task.StatusId;
        _loadedTaskStatus = task.StatusId;
        TaskCompletion = task.CompletionPercentage;
        TaskIsArchived = task.IsArchived;
        NotifyTaskDetailsChanged();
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
        if (CategoryId is null || !Categories.Any(category => category.CategoryId == CategoryId && (category.IsActive || (ProjectId > 0 && CategoryId == _loadedCategoryId))))
            throw new ApiException(400, "Select an active Project Category. This legacy Project has no saved Category assignment.");
        if (!Currencies.Any(currency => string.Equals(currency.CurrencyCode, CurrencyCode, StringComparison.OrdinalIgnoreCase) && (currency.IsActive || (ProjectId > 0 && string.Equals(CurrencyCode, _loadedCurrencyCode, StringComparison.OrdinalIgnoreCase)))))
            throw new ApiException(400, "Select an active Project Currency. This legacy Project has no saved Currency assignment.");
        if (ProjectPriority is null || !Priorities.Any(priority => priority.Value == ProjectPriority && (priority.IsActive || (ProjectId > 0 && ProjectPriority == _loadedProjectPriority))))
            throw new ApiException(400, "Select an active Project Priority.");
        if (ProjectStatusId is null || !Statuses.Any(status => status.StatusId == ProjectStatusId && (status.IsActive || (ProjectId > 0 && ProjectStatusId == _loadedProjectStatus))))
            throw new ApiException(400, "Select an active Project Status.");
    }

    private void ValidateTaskLookups()
    {
        if (AssignedEmployeeId is null || !Employees.Any(employee => employee.EmployeeId == AssignedEmployeeId && employee.IsEnabled))
            throw new ApiException(400, "Select an active Assigned Employee.");
        if (TaskPriority is null || !Priorities.Any(priority => priority.Value == TaskPriority && (priority.IsActive || (TaskId > 0 && TaskPriority == _loadedTaskPriority))))
            throw new ApiException(400, "Select an active Task Priority.");
        if (TaskStatusId is null || !Statuses.Any(status => status.StatusId == TaskStatusId && (status.IsActive || (TaskId > 0 && TaskStatusId == _loadedTaskStatus))))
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

    private int? DefaultPriorityId => Priorities.FirstOrDefault(priority => priority.IsActive)?.Value;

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
        finally
        {
            IsBusy = false;
            if (_pendingProjectSelectionId.HasValue)
                _ = DrainProjectSelectionLoadsAsync();
            else if (_pendingDataRefreshes.Count > 0)
            {
                var pending = _pendingDataRefreshes.ToArray();
                _pendingDataRefreshes.Clear();
                _ = RefreshChangedDataAsync(pending);
            }
        }
    }

    private async Task DrainProjectSelectionLoadsAsync()
    {
        if (_projectSelectionLoadRunning || IsBusy)
            return;
        _projectSelectionLoadRunning = true;
        try
        {
            while (_pendingProjectSelectionId is { } projectId && !IsBusy)
            {
                _pendingProjectSelectionId = null;
                await LoadProjectAsync(projectId);
            }
        }
        finally
        {
            _projectSelectionLoadRunning = false;
            if (_pendingProjectSelectionId.HasValue && !IsBusy)
                _ = DrainProjectSelectionLoadsAsync();
        }
    }

    private static DateTimeOffset Today => new(DateTime.Today);
}

/// <summary>Accessible priority selector item.</summary>
public sealed record PriorityOption(int Value, string Name, bool IsActive);
public sealed record FilterLookupOption(string Value, string Label);

public sealed class FilterConditionEditor : ObservableObject
{
    public static IReadOnlyList<string> ProjectFields { get; } = ["ProjectName", "Description", "ProjectManager", "Category", "StartDate", "EndDate", "CurrencyCode", "EstimatedBudget", "EstimatedEffortBudget", "Priority", "Status", "ProjectLocation", "Progress"];
    public static IReadOnlyList<string> TaskFields { get; } = ["TaskId", "TaskName", "Description", "AssignedEmployee", "BeginDate", "EndDate", "Cost", "CostInDays", "Priority", "Status", "CompletionPercentage"];
    private readonly IReadOnlyList<string> fields;
    private readonly Func<string, IReadOnlyList<FilterLookupOption>> lookupProvider;
    private string _field;
    private string operation = string.Empty;
    private string value = string.Empty;
    private string secondValue = string.Empty;
    public FilterConditionEditor(IReadOnlyList<string> fields, Func<string, IReadOnlyList<FilterLookupOption>> lookupProvider) { this.fields = fields; this.lookupProvider = lookupProvider; _field = fields[0]; operation = Operators[0]; }
    public IReadOnlyList<string> Fields => fields;
    public IReadOnlyList<FilterLookupOption> LookupOptions => lookupProvider(Field);
    public Visibility LookupVisibility => Field is "ProjectManager" or "Category" or "CurrencyCode" or "Priority" or "Status" or "AssignedEmployee" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility TextValueVisibility => LookupVisibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    public IReadOnlyList<string> Operators => Field switch
    {
        "StartDate" or "EndDate" or "BeginDate" => ["Equals", "Before", "After", "Between", "IsEmpty", "IsNotEmpty"],
        "ProjectManager" or "Category" or "Priority" or "Status" or "AssignedEmployee" => ["Equals", "NotEquals", "IsEmpty", "IsNotEmpty"],
        "EstimatedBudget" or "EstimatedEffortBudget" or "Progress" or "TaskId" or "Cost" or "CostInDays" or "CompletionPercentage" => ["Equals", "NotEquals", "GreaterThan", "LessThan", "Between", "IsEmpty", "IsNotEmpty"],
        _ => ["Equals", "NotEquals", "Contains", "StartsWith", "DoesNotContain", "IsEmpty", "IsNotEmpty"]
    };
    public string Field { get => _field; set { if (SetProperty(ref _field, value)) { Operation = Operators[0]; OnPropertyChanged(nameof(Operators)); OnPropertyChanged(nameof(NeedsSecondValue)); OnPropertyChanged(nameof(SecondValueVisibility)); OnPropertyChanged(nameof(NeedsValue)); OnPropertyChanged(nameof(LookupOptions)); OnPropertyChanged(nameof(LookupVisibility)); OnPropertyChanged(nameof(TextValueVisibility)); } } }
    public string Operation { get => operation; set { if (SetProperty(ref operation, value)) { OnPropertyChanged(nameof(NeedsSecondValue)); OnPropertyChanged(nameof(SecondValueVisibility)); OnPropertyChanged(nameof(NeedsValue)); } } }
    public string Value { get => value; set => SetProperty(ref this.value, value); }
    public string SecondValue { get => secondValue; set => SetProperty(ref secondValue, value); }
    public bool NeedsSecondValue => Operation == "Between";
    public Visibility SecondValueVisibility => NeedsSecondValue ? Visibility.Visible : Visibility.Collapsed;
    public bool NeedsValue => Operation is not ("IsEmpty" or "IsNotEmpty");
    public bool HasValue => !NeedsValue || !string.IsNullOrWhiteSpace(Value) && (!NeedsSecondValue || !string.IsNullOrWhiteSpace(SecondValue));
    public ListFilterCondition ToContract() => new(Field, Operation, Value, NeedsSecondValue ? SecondValue : null);
}
