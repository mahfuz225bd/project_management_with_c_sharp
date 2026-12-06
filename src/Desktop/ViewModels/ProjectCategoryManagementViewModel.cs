using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Xaml;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Infrastructure.Http;

namespace Desktop.ViewModels;

/// <summary>CRUD state for shared Project categories; removal is a reversible deactivation.</summary>
public partial class ProjectCategoryManagementViewModel(ProjectManagementApiClient apiClient) : ObservableObject
{
    public ObservableCollection<ProjectCategoryResponse> Categories { get; } = [];

    [ObservableProperty] public partial ProjectCategoryResponse? SelectedCategory { get; set; }
    [ObservableProperty] public partial string CategoryName { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsActive { get; set; } = true;
    [ObservableProperty] public partial bool IncludeInactive { get; set; } = true;
    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = "Load Project categories.";

    public Visibility BusyVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;
    public Visibility SelectedVisibility => SelectedCategory is null ? Visibility.Collapsed : Visibility.Visible;
    public Visibility ActiveCategoryVisibility => SelectedCategory is { IsActive: true } ? Visibility.Visible : Visibility.Collapsed;
    public Visibility InactiveCategoryVisibility => SelectedCategory is { IsActive: false } ? Visibility.Visible : Visibility.Collapsed;
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(BusyVisibility));
    partial void OnSelectedCategoryChanged(ProjectCategoryResponse? value)
    {
        if (value is not null)
        {
            CategoryName = value.CategoryName;
            IsActive = value.IsActive;
        }
        OnPropertyChanged(nameof(SelectedVisibility));
        OnPropertyChanged(nameof(ActiveCategoryVisibility));
        OnPropertyChanged(nameof(InactiveCategoryVisibility));
    }

    [RelayCommand] public async Task LoadAsync() => await ExecuteAsync(LoadCategoriesAsync);
    [RelayCommand] private async Task RefreshAsync() => await ExecuteAsync(LoadCategoriesAsync);
    [RelayCommand] private void NewCategory() { SelectedCategory = null; CategoryName = string.Empty; IsActive = true; StatusMessage = "Creating a new category."; }

    [RelayCommand]
    private async Task SaveAsync() => await ExecuteAsync(async cancellationToken =>
    {
        if (string.IsNullOrWhiteSpace(CategoryName))
            throw new ApiException(400, "Category name is required.");
        var request = new UpsertProjectCategoryRequest { CategoryName = CategoryName.Trim(), IsActive = IsActive };
        var saved = SelectedCategory is null
            ? await apiClient.CreateCategoryAsync(request, cancellationToken)
            : await apiClient.UpdateCategoryAsync(SelectedCategory.CategoryId, request, cancellationToken);
        await LoadCategoriesAsync(cancellationToken);
        SelectedCategory = Categories.FirstOrDefault(x => x.CategoryId == saved.CategoryId);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Configuration"));
        StatusMessage = "Category saved to the central database.";
    });

    [RelayCommand]
    private async Task DeactivateAsync() => await ExecuteAsync(async cancellationToken =>
    {
        var selected = SelectedCategory ?? throw new ApiException(400, "Select a category first.");
        await apiClient.UpdateCategoryAsync(selected.CategoryId, new UpsertProjectCategoryRequest
        {
            CategoryName = selected.CategoryName,
            IsActive = false
        }, cancellationToken);
        await LoadCategoriesAsync(cancellationToken);
        SelectedCategory = Categories.FirstOrDefault(x => x.CategoryId == selected.CategoryId);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Configuration"));
        StatusMessage = "Category deactivated. Existing Projects retain their category history.";
    });

    [RelayCommand]
    private async Task ReactivateAsync() => await ExecuteAsync(async cancellationToken =>
    {
        var selected = SelectedCategory ?? throw new ApiException(400, "Select a category first.");
        await apiClient.UpdateCategoryAsync(selected.CategoryId, new UpsertProjectCategoryRequest
        {
            CategoryName = CategoryName.Trim(),
            IsActive = true
        }, cancellationToken);
        await LoadCategoriesAsync(cancellationToken);
        SelectedCategory = Categories.FirstOrDefault(x => x.CategoryId == selected.CategoryId);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Configuration"));
        StatusMessage = "Category reactivated.";
    });

    private async Task LoadCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await apiClient.GetCategoriesAsync(IncludeInactive, cancellationToken);
        Categories.Clear();
        foreach (var category in categories) Categories.Add(category);
        StatusMessage = Categories.Count == 0 ? "No categories found." : $"Loaded {Categories.Count} Project category record(s).";
    }

    private async Task ExecuteAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        try { await action(CancellationToken.None); }
        catch (ApiException exception) { StatusMessage = exception.Message; }
        catch (HttpRequestException) { StatusMessage = "The API is unreachable. No category changes were saved."; }
        catch (Exception exception) { Desktop.DesktopDiagnostics.Write(exception, "Project category management"); StatusMessage = "Category operation failed. Check the local diagnostic log."; }
        finally { IsBusy = false; }
    }
}
