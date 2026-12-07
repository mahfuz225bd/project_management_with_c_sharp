using Microsoft.UI.Xaml.Controls;
using Desktop.ViewModels;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Desktop;

/// <summary>
/// The main content page displayed inside the application window.
/// </summary>
public sealed partial class MainPage : Page
{
    public MainPageViewModel ViewModel { get; } = new(App.ApiClient);

    public MainPage()
    {
        InitializeComponent();
        ViewModel.RefreshSection = RefreshSectionAsync;
        Loaded += OnLoaded;
    }

    private Task RefreshSectionAsync(string section) => section switch
    {
        "Projects" => ProjectWorkspaceControl.RefreshAsync(),
        "Employees" => EmployeeManagementControl.RefreshAsync(),
        "Settings" => SettingsManagement.RefreshAsync(),
        "Sync status" => SyncStatusControl.RefreshSectionAsync(),
        _ => Task.CompletedTask
    };

    private async void OnLoaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        await ViewModel.LoadDashboardAsync();
    }

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            ViewModel.NavigateTo("Settings");
            return;
        }

        if (args.SelectedItem is NavigationViewItem item && item.Tag is string section)
            ViewModel.NavigateTo(section);
    }
}
