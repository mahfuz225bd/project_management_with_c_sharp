using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Infrastructure.Http;

namespace Desktop.ViewModels;

/// <summary>MVVM workflows for shared Project/Task status and currency configuration.</summary>
public partial class ProjectConfigurationSettingsViewModel(ProjectManagementApiClient apiClient) : ObservableObject
{
    public ObservableCollection<ProjectTaskStatusResponse> Statuses { get; } = [];
    public ObservableCollection<CurrencyResponse> Currencies { get; } = [];
    public ObservableCollection<ProjectPriorityResponse> Priorities { get; } = [];

    [ObservableProperty] public partial ProjectTaskStatusResponse? SelectedStatus { get; set; }
    [ObservableProperty] public partial CurrencyResponse? SelectedCurrency { get; set; }
    [ObservableProperty] public partial string StatusName { get; set; } = string.Empty;
    [ObservableProperty] public partial decimal CompletionPercentage { get; set; }
    [ObservableProperty] public partial bool StatusIsActive { get; set; } = true;
    [ObservableProperty] public partial string CurrencyCode { get; set; } = string.Empty;
    [ObservableProperty] public partial string CurrencyName { get; set; } = string.Empty;
    [ObservableProperty] public partial bool CurrencyIsActive { get; set; } = true;
    [ObservableProperty] public partial ProjectPriorityResponse? SelectedPriority { get; set; }
    [ObservableProperty] public partial string PriorityName { get; set; } = string.Empty;
    [ObservableProperty] public partial bool PriorityIsActive { get; set; } = true;
    [ObservableProperty] public partial bool IncludeInactive { get; set; }
    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = "Load shared configuration from the API.";
    public bool IsCurrencyCodeEditable => SelectedCurrency is null;

    [RelayCommand] public async Task LoadAsync() => await ExecuteAsync(LoadConfigurationAsync);
    [RelayCommand] private async Task RefreshAsync() => await ExecuteAsync(LoadConfigurationAsync);

    [RelayCommand]
    private async Task SavePriorityAsync() => await ExecuteAsync(async ct =>
    {
        if (SelectedPriority is null) throw new ApiException(400, "Select one of the three stable priority values to rename or deactivate.");
        if (string.IsNullOrWhiteSpace(PriorityName)) throw new ApiException(400, "Priority name is required.");
        var response = await apiClient.UpdatePriorityAsync(SelectedPriority.PriorityId,
            new UpdateProjectPriorityRequest { PriorityName = PriorityName.Trim(), IsActive = PriorityIsActive }, ct);
        await LoadConfigurationAsync(ct);
        SelectedPriority = Priorities.FirstOrDefault(priority => priority.PriorityId == response.PriorityId);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Configuration"));
        StatusMessage = "Priority configuration saved; the stable numeric value was preserved.";
    });

    [RelayCommand]
    private void NewStatus()
    {
        SelectedStatus = null;
        StatusName = string.Empty;
        CompletionPercentage = 0;
        StatusIsActive = true;
        StatusMessage = "Creating a shared Project/Task status.";
    }

    [RelayCommand]
    private async Task SaveStatusAsync() => await ExecuteAsync(async ct =>
    {
        if (string.IsNullOrWhiteSpace(StatusName)) throw new ApiException(400, "Status name is required.");
        var request = new UpsertProjectTaskStatusRequest { StatusName = StatusName.Trim(), CompletionPercentage = CompletionPercentage, IsActive = StatusIsActive };
        var response = SelectedStatus is null
            ? await apiClient.CreateStatusAsync(request, ct)
            : await apiClient.UpdateStatusAsync(SelectedStatus.StatusId, request, ct);
        await LoadConfigurationAsync(ct);
        SelectedStatus = Statuses.FirstOrDefault(status => status.StatusId == response.StatusId);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Configuration"));
        StatusMessage = "Shared status saved. Existing Tasks and Projects were recalculated by the API if the completion mapping changed.";
    });

    [RelayCommand]
    private void NewCurrency()
    {
        SelectedCurrency = null;
        CurrencyCode = string.Empty;
        CurrencyName = string.Empty;
        CurrencyIsActive = true;
        StatusMessage = "Creating a currency using its ISO 4217 code.";
    }

    [RelayCommand]
    private async Task SaveCurrencyAsync() => await ExecuteAsync(async ct =>
    {
        if (string.IsNullOrWhiteSpace(CurrencyCode) || string.IsNullOrWhiteSpace(CurrencyName))
            throw new ApiException(400, "Currency code and name are required.");
        var request = new UpsertCurrencyRequest { CurrencyCode = CurrencyCode.Trim().ToUpperInvariant(), CurrencyName = CurrencyName.Trim(), IsActive = CurrencyIsActive };
        var response = await apiClient.UpsertCurrencyAsync(request, ct);
        await LoadConfigurationAsync(ct);
        SelectedCurrency = Currencies.FirstOrDefault(currency => currency.CurrencyCode == response.CurrencyCode);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Configuration"));
        StatusMessage = "Currency saved. Existing Project currency values were not converted.";
    });

    partial void OnSelectedStatusChanged(ProjectTaskStatusResponse? value)
    {
        if (value is null) return;
        StatusName = value.StatusName;
        CompletionPercentage = value.CompletionPercentage;
        StatusIsActive = value.IsActive;
    }

    partial void OnSelectedCurrencyChanged(CurrencyResponse? value)
    {
        OnPropertyChanged(nameof(IsCurrencyCodeEditable));
        if (value is null) return;
        CurrencyCode = value.CurrencyCode;
        CurrencyName = value.CurrencyName;
        CurrencyIsActive = value.IsActive;
    }

    partial void OnSelectedPriorityChanged(ProjectPriorityResponse? value)
    {
        if (value is null) return;
        PriorityName = value.PriorityName;
        PriorityIsActive = value.IsActive;
    }

    private async Task LoadConfigurationAsync(CancellationToken ct)
    {
        var statuses = await apiClient.GetStatusesAsync(IncludeInactive, ct);
        var currencies = await apiClient.GetCurrenciesAsync(IncludeInactive, ct);
        var priorities = await apiClient.GetPrioritiesAsync(IncludeInactive, ct);
        Replace(Statuses, statuses);
        Replace(Currencies, currencies);
        Replace(Priorities, priorities);
        StatusMessage = $"Loaded {statuses.Count} shared status(es), {currencies.Count} currencies, and {priorities.Count} priorities from the API.";
    }

    private async Task ExecuteAsync(Func<CancellationToken, Task> operation)
    {
        if (IsBusy) return;
        IsBusy = true;
        try { await operation(CancellationToken.None); }
        catch (ApiException ex) { StatusMessage = ex.Message; }
        catch (HttpRequestException) { StatusMessage = "The API is unreachable. Configuration was not saved."; }
        catch (Exception ex) { Desktop.DesktopDiagnostics.Write(ex, "Project configuration settings"); StatusMessage = "Configuration could not be loaded. Check the local diagnostic log."; }
        finally { IsBusy = false; }
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values) target.Add(value);
    }
}
