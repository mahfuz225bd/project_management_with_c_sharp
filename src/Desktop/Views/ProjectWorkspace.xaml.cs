using Desktop.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using ProjectManagement.Contracts.Projects;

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

    public Task RefreshAsync() => ViewModel.RefreshAsync();

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        await ViewModel.LoadAsync();
    }

    private void OnWorkspaceSizeChanged(object sender, Microsoft.UI.Xaml.SizeChangedEventArgs args)
    {
        var narrow = args.NewSize.Width < 960;
        ProjectLayout.ColumnDefinitions[0].Width = narrow ? new GridLength(1, GridUnitType.Star) : new GridLength(280);
        ProjectLayout.ColumnDefinitions[1].Width = narrow ? new GridLength(1, GridUnitType.Star) : new GridLength(1, GridUnitType.Star);
        Grid.SetColumn(ProjectListCard, 0);
        Grid.SetRow(ProjectListCard, 0);
        Grid.SetColumn(ProjectForm, narrow ? 0 : 1);
        Grid.SetRow(ProjectForm, narrow ? 1 : 0);
        SetResponsiveFields(ProjectDateFields, narrow);
        SetResponsiveFields(ProjectBudgetFields, narrow);
        SetResponsiveFields(ProjectConfigurationFields, narrow);
        SetResponsiveFields(TaskDateFields, narrow);
        SetResponsiveFields(TaskCostFields, narrow);
        SetResponsiveFields(TaskPriorityStatusFields, narrow);
        TaskEditorPanel.Width = Math.Min(520, Math.Max(280, args.NewSize.Width * 0.9));
    }

    private static void SetResponsiveFields(Grid grid, bool stacked)
    {
        var fields = grid.Children.OfType<FrameworkElement>().ToArray();
        for (var index = 0; index < grid.ColumnDefinitions.Count; index++)
            grid.ColumnDefinitions[index].Width = index == 0 || !stacked ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        for (var index = 0; index < grid.RowDefinitions.Count; index++)
            grid.RowDefinitions[index].Height = index == 0 || stacked ? GridLength.Auto : new GridLength(0);
        for (var index = 0; index < fields.Length; index++)
        {
            Grid.SetColumn(fields[index], stacked ? 0 : index);
            Grid.SetRow(fields[index], stacked ? index : 0);
        }
    }

    private async void OnTaskDetailsClick(object sender, RoutedEventArgs args)
    {
        if ((sender as FrameworkElement)?.DataContext is TaskListItemResponse task)
            await ViewModel.ShowTaskDetailsAsync(task);
    }

    private async void OnTaskEditClick(object sender, RoutedEventArgs args)
    {
        if ((sender as FrameworkElement)?.DataContext is TaskListItemResponse task)
            await ViewModel.EditTaskAsync(task);
    }

    private void OnEditLoadedTaskClick(object sender, RoutedEventArgs args) => ViewModel.EnterTaskEditMode();
}
