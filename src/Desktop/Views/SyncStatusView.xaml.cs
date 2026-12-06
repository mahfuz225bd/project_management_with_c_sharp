using Desktop.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Desktop.Views;

/// <summary>Synchronization status view.</summary>
public sealed partial class SyncStatusView : UserControl
{
    public SyncStatusViewModel ViewModel { get; } = new(App.ApiClient, App.LocalStore);

    public SyncStatusView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public Task RefreshSectionAsync() => ViewModel.RefreshAsync();

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        await ViewModel.RefreshAsync();
    }
}
