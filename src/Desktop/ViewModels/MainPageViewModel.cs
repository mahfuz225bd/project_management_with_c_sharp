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

    [ObservableProperty]
    public partial string SyncMessage { get; set; } = "Checking connection…";

    public Visibility DashboardVisibility => CurrentSection == "Dashboard" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ProfileVisibility => CurrentSection == "My profile" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility SettingsVisibility => CurrentSection == "Settings" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility PlaceholderVisibility => CurrentSection is "Dashboard" or "My profile" or "Settings" ? Visibility.Collapsed : Visibility.Visible;

    partial void OnCurrentSectionChanged(string value)
    {
        OnPropertyChanged(nameof(DashboardVisibility));
        OnPropertyChanged(nameof(ProfileVisibility));
        OnPropertyChanged(nameof(SettingsVisibility));
        OnPropertyChanged(nameof(PlaceholderVisibility));
    }

    public void NavigateTo(string section) => CurrentSection = section;

    [RelayCommand]
    private void ShowDashboard() => CurrentSection = "Dashboard";

    [RelayCommand]
    private void ShowProfile() => CurrentSection = "My profile";

    [RelayCommand]
    private void ShowProjects() => CurrentSection = "Projects";

    [RelayCommand]
    private void ShowTasks() => CurrentSection = "Tasks";

    [RelayCommand]
    private void ShowSync() => CurrentSection = "Sync status";

    [RelayCommand]
    private void ShowSettings() => CurrentSection = "Settings";

    [RelayCommand]
    private void Refresh()
    {
        SyncMessage = "Connection check is not configured yet.";
    }
}
