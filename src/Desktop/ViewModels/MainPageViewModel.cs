using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Xaml;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Infrastructure.Http;

namespace Desktop.ViewModels;

/// <summary>
/// Main shell ViewModel using CommunityToolkit.Mvvm source generators.
/// </summary>
public partial class MainPageViewModel : ObservableObject, IRecipient<ManagementDataChangedMessage>
{
    private readonly ProjectManagementApiClient apiClient;
    private bool _dashboardRefreshPending;
    public Func<string, Task>? RefreshSection { get; set; }

    public MainPageViewModel(ProjectManagementApiClient apiClient)
    {
        this.apiClient = apiClient;
        WeakReferenceMessenger.Default.Register(this);
    }
    public System.Collections.ObjectModel.ObservableCollection<TaskListItemResponse> UpcomingTasks { get; } = [];
    [ObservableProperty]
    public partial string CurrentSection { get; set; } = "Dashboard";

    public Visibility DashboardVisibility => CurrentSection == "Dashboard" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility SettingsVisibility => CurrentSection == "Settings" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ProjectWorkspaceVisibility => CurrentSection == "Projects" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EmployeeWorkspaceVisibility => CurrentSection == "Employees" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility SyncWorkspaceVisibility => CurrentSection == "Sync status" ? Visibility.Visible : Visibility.Collapsed;

    [ObservableProperty] public partial bool IsDashboardBusy { get; set; }
    [ObservableProperty] public partial bool IsRefreshBusy { get; set; }
    [ObservableProperty] public partial string RefreshMessage { get; set; } = string.Empty;
    public Visibility RefreshBusyVisibility => IsRefreshBusy ? Visibility.Visible : Visibility.Collapsed;
    [ObservableProperty] public partial string DashboardMessage { get; set; } = "Dashboard data has not loaded yet.";
    [ObservableProperty] public partial int ActiveProjectCount { get; set; }
    [ObservableProperty] public partial int CompletedProjectCount { get; set; }
    [ObservableProperty] public partial int DeferredProjectCount { get; set; }
    [ObservableProperty] public partial int ActiveTaskCount { get; set; }
    [ObservableProperty] public partial int TotalTaskCount { get; set; }
    [ObservableProperty] public partial int PendingTaskCount { get; set; }
    [ObservableProperty] public partial int CompletedTaskCount { get; set; }
    [ObservableProperty] public partial int OverdueTaskCount { get; set; }

    partial void OnCurrentSectionChanged(string value)
    {
        OnPropertyChanged(nameof(DashboardVisibility));
        OnPropertyChanged(nameof(SettingsVisibility));
        OnPropertyChanged(nameof(ProjectWorkspaceVisibility));
        OnPropertyChanged(nameof(EmployeeWorkspaceVisibility));
        OnPropertyChanged(nameof(SyncWorkspaceVisibility));
        if (value == "Dashboard")
            _ = LoadDashboardAsync();
    }

    partial void OnIsRefreshBusyChanged(bool value) => OnPropertyChanged(nameof(RefreshBusyVisibility));

    public void NavigateTo(string section) => CurrentSection = section;

    public void Receive(ManagementDataChangedMessage message)
    {
        if (ReferenceEquals(message.Source, this))
            return;
        if (IsDashboardBusy)
            _dashboardRefreshPending = true;
        else
            _ = LoadDashboardAsync();
    }

    [RelayCommand]
    private void ShowDashboard() => CurrentSection = "Dashboard";

    [RelayCommand]
    private void ShowProjects() => CurrentSection = "Projects";

    [RelayCommand]
    private void ShowEmployees() => CurrentSection = "Employees";

    [RelayCommand]
    private void ShowSync() => CurrentSection = "Sync status";

    [RelayCommand]
    private void ShowSettings() => CurrentSection = "Settings";

    [RelayCommand]
    public async Task RefreshDashboardAsync() => await LoadDashboardAsync();

    [RelayCommand]
    private async Task RefreshCurrentSectionAsync()
    {
        if (IsRefreshBusy)
            return;
        IsRefreshBusy = true;
        RefreshMessage = "Refreshing…";
        try
        {
            if (CurrentSection == "Dashboard")
                await LoadDashboardAsync();
            else if (RefreshSection is not null)
                await RefreshSection(CurrentSection);
            RefreshMessage = $"{CurrentSection} refreshed.";
        }
        catch (Exception exception)
        {
            Desktop.DesktopDiagnostics.Write(exception, "Manual section refresh");
            RefreshMessage = $"{CurrentSection} could not be refreshed. Check the section message or local diagnostic log.";
        }
        finally
        {
            IsRefreshBusy = false;
        }
    }

    public async Task LoadDashboardAsync()
    {
        if (IsDashboardBusy)
            return;

        IsDashboardBusy = true;
        _dashboardRefreshPending = false;
        try
        {
            var projects = await GetAllProjectsAsync();
            var tasks = await GetAllTasksAsync();
            ActiveProjectCount = projects.Count(item => !IsClosedStatus(item.StatusName));
            CompletedProjectCount = projects.Count(item => item.StatusName.Equals("Completed", StringComparison.OrdinalIgnoreCase));
            DeferredProjectCount = projects.Count(item => item.StatusName.Contains("Deferred", StringComparison.OrdinalIgnoreCase) || item.StatusName.Contains("Waiting", StringComparison.OrdinalIgnoreCase));
            TotalTaskCount = tasks.Count;
            CompletedTaskCount = tasks.Count(item => item.StatusName.Equals("Completed", StringComparison.OrdinalIgnoreCase));
            ActiveTaskCount = tasks.Count(item => !item.StatusName.Equals("Completed", StringComparison.OrdinalIgnoreCase));
            PendingTaskCount = ActiveTaskCount;
            OverdueTaskCount = tasks.Count(item => item.EndDate is { } due && due < DateOnly.FromDateTime(DateTime.Today) && !item.StatusName.Equals("Completed", StringComparison.OrdinalIgnoreCase));
            UpcomingTasks.Clear();
            foreach (var task in tasks.Where(item => item.EndDate is { } due && due >= DateOnly.FromDateTime(DateTime.Today))
                         .OrderBy(item => item.EndDate).Take(8))
                UpcomingTasks.Add(task);
            DashboardMessage = projects.Count == 0 && tasks.Count == 0
                ? "No active Projects or Tasks were returned by the API."
                : $"Loaded live data: {projects.Count} active Project(s), {tasks.Count} active Task(s).";
        }
        catch (ApiException exception)
        {
            DashboardMessage = $"Dashboard data could not be loaded: {exception.Message}";
        }
        catch (HttpRequestException)
        {
            DashboardMessage = "Dashboard is offline. Start the API and confirm /health/ready, then refresh.";
        }
        catch (Exception exception)
        {
            Desktop.DesktopDiagnostics.Write(exception, "Dashboard refresh");
            DashboardMessage = "Dashboard data could not be loaded. Check the local diagnostic log.";
        }
        finally
        {
            IsDashboardBusy = false;
            if (_dashboardRefreshPending)
            {
                _dashboardRefreshPending = false;
                _ = LoadDashboardAsync();
            }
        }
    }

    private static bool IsClosedStatus(string statusName) => statusName.Equals("Completed", StringComparison.OrdinalIgnoreCase)
        || statusName.Contains("Deferred", StringComparison.OrdinalIgnoreCase)
        || statusName.Contains("Waiting", StringComparison.OrdinalIgnoreCase);

    private async Task<List<ProjectListItemResponse>> GetAllProjectsAsync()
    {
        var rows = new List<ProjectListItemResponse>();
        var page = 1;
        PagedResponse<ProjectListItemResponse> result;
        do
        {
            result = await apiClient.GetProjectsPageAsync(page, 100, null, false, CancellationToken.None);
            rows.AddRange(result.Items);
            page++;
        } while (rows.Count < result.TotalCount);
        return rows;
    }

    private async Task<List<TaskListItemResponse>> GetAllTasksAsync()
    {
        var rows = new List<TaskListItemResponse>();
        var page = 1;
        PagedResponse<TaskListItemResponse> result;
        do
        {
            result = await apiClient.GetTasksPageAsync(page, 100, null, null, false, CancellationToken.None);
            rows.AddRange(result.Items);
            page++;
        } while (rows.Count < result.TotalCount);
        return rows;
    }

}
