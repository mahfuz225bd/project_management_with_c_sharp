using Desktop.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Desktop.Views;

/// <summary>Project workspace view. Loading is triggered only when the control enters the visual tree.</summary>
public sealed partial class ProjectWorkspace : UserControl
{
    public ProjectWorkspaceViewModel ViewModel { get; } = new(App.ApiClient, App.ApiSession, App.LocalStore);

    public ProjectWorkspace()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        await ViewModel.LoadAsync();
    }
}
