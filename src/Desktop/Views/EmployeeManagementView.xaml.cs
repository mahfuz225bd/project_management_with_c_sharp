using Desktop.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Desktop.Views;

/// <summary>Employee directory host that loads persisted records on first display.</summary>
public sealed partial class EmployeeManagementView : UserControl
{
    public EmployeeManagementViewModel ViewModel { get; } = new(App.ApiClient);
    public EmployeeManagementView() { InitializeComponent(); Loaded += OnLoaded; }
    public Task RefreshAsync() => ViewModel.LoadAsync();
    private async void OnLoaded(object sender, RoutedEventArgs args) { Loaded -= OnLoaded; await ViewModel.LoadAsync(); }
}
