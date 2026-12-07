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
        ProjectFormColumns.ColumnDefinitions[0].Width = new GridLength(args.NewSize.Width < 700 ? 140 : 190);
        TaskEditColumns.ColumnDefinitions[0].Width = new GridLength(args.NewSize.Width < 700 ? 120 : 150);
        TaskEditorPanel.Width = Math.Min(1800, Math.Max(360, args.NewSize.Width * 0.92));
    }

    private void OnProjectFormSizeChanged(object sender, Microsoft.UI.Xaml.SizeChangedEventArgs args)
    {
        if (args.NewSize.Height <= 0)
            return;
        ProjectListCard.Height = args.NewSize.Height;
    }

    private void OnProjectPageSizeChanged(object sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: int size } && size != ViewModel.ProjectPageSize)
        {
            ViewModel.ProjectPageSize = size;
            ViewModel.ProjectPage = 1;
            ViewModel.SearchCommand.Execute(null);
        }
    }

    private void OnTaskPageSizeChanged(object sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: int size } && size != ViewModel.TaskPageSize)
        {
            ViewModel.TaskPageSize = size;
            ViewModel.TaskPage = 1;
            ViewModel.SearchTasksCommand.Execute(null);
        }
    }

    private void OnRemoveProjectFilterClick(object sender, RoutedEventArgs args)
    {
        if ((sender as FrameworkElement)?.DataContext is FilterConditionEditor filter)
            ViewModel.ProjectFilters.Remove(filter);
    }

    private void OnRemoveTaskFilterClick(object sender, RoutedEventArgs args)
    {
        if ((sender as FrameworkElement)?.DataContext is FilterConditionEditor filter)
            ViewModel.TaskFilters.Remove(filter);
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

    private static void SetAdaptiveColumns(Grid grid, int columnCount)
    {
        var children = grid.Children.OfType<FrameworkElement>().ToArray();
        var columns = Math.Clamp(columnCount, 1, children.Length);
        grid.ColumnDefinitions.Clear();
        grid.RowDefinitions.Clear();
        for (var column = 0; column < columns; column++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = columns == 7 ? 170 : 0 });
        var rows = (int)Math.Ceiling(children.Length / (double)columns);
        for (var row = 0; row < rows; row++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var index = 0; index < children.Length; index++)
        {
            Grid.SetColumn(children[index], index % columns);
            Grid.SetRow(children[index], index / columns);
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

    private async void OnDeleteTaskClick(object sender, RoutedEventArgs args)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Permanently delete task?",
            Content = $"Delete ‘{ViewModel.TaskName}’? This cannot be undone.",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            await ViewModel.DeleteTaskCommand.ExecuteAsync(null);
    }
}
