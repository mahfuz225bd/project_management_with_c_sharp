using Desktop.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Desktop.Views;

/// <summary>Hosts Project category management and loads server data on first display.</summary>
public sealed partial class ProjectCategoryManagementView : UserControl
{
    public ProjectCategoryManagementViewModel ViewModel { get; } = new(App.ApiClient);
    public ProjectCategoryManagementView() { InitializeComponent(); Loaded += OnLoaded; }
    public Task RefreshAsync() => ViewModel.LoadAsync();
    private async void OnLoaded(object sender, RoutedEventArgs args) { Loaded -= OnLoaded; await ViewModel.LoadAsync(); }
}
