using Desktop.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Desktop.Views;

/// <summary>Unified configuration tabs for categories, statuses, currencies, and priority status.</summary>
public sealed partial class SettingsManagementView : UserControl
{
    public ProjectConfigurationSettingsViewModel ViewModel { get; } = new(App.ApiClient);

    public SettingsManagementView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public async Task RefreshAsync()
    {
        await ViewModel.LoadAsync();
        await CategoriesView.RefreshAsync();
    }

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        await ViewModel.LoadAsync();
    }
}
