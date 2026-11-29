using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;

namespace Desktop.ViewModels;

/// <summary>
/// Main shell ViewModel using CommunityToolkit.Mvvm source generators.
/// </summary>
public partial class MainPageViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string CurrentSection { get; set; } = "Dashboard";

    public Visibility DashboardVisibility => CurrentSection == "Dashboard" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility SettingsVisibility => CurrentSection == "Settings" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ProjectWorkspaceVisibility => CurrentSection is "Projects" or "Tasks" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EmployeeWorkspaceVisibility => CurrentSection == "Employees" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility SyncWorkspaceVisibility => CurrentSection == "Sync status" ? Visibility.Visible : Visibility.Collapsed;

    partial void OnCurrentSectionChanged(string value)
    {
        OnPropertyChanged(nameof(DashboardVisibility));
        OnPropertyChanged(nameof(SettingsVisibility));
        OnPropertyChanged(nameof(ProjectWorkspaceVisibility));
        OnPropertyChanged(nameof(EmployeeWorkspaceVisibility));
        OnPropertyChanged(nameof(SyncWorkspaceVisibility));
    }

    public void NavigateTo(string section) => CurrentSection = section;

    [RelayCommand]
    private void ShowDashboard() => CurrentSection = "Dashboard";

    [RelayCommand]
    private void ShowProjects() => CurrentSection = "Projects";

    [RelayCommand]
    private void ShowTasks() => CurrentSection = "Tasks";

    [RelayCommand]
    private void ShowEmployees() => CurrentSection = "Employees";

    [RelayCommand]
    private void ShowSync() => CurrentSection = "Sync status";

    [RelayCommand]
    private void ShowSettings() => CurrentSection = "Settings";

}
