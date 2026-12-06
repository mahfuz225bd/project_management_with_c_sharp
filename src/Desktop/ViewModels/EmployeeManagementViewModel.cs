using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Xaml;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Infrastructure.Http;

namespace Desktop.ViewModels;

/// <summary>Desktop employee directory CRUD state. Credential management is intentionally excluded.</summary>
public partial class EmployeeManagementViewModel : ObservableObject, IRecipient<ManagementDataChangedMessage>
{
    private readonly ProjectManagementApiClient apiClient;
    public ObservableCollection<EmployeeResponse> Employees { get; } = [];

    [ObservableProperty] public partial EmployeeResponse? SelectedEmployee { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IncludeInactive { get; set; }
    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = "Load employees to manage the directory.";
    [ObservableProperty] public partial int EmployeeId { get; set; }
    [ObservableProperty] public partial string FirstName { get; set; } = string.Empty;
    [ObservableProperty] public partial string LastName { get; set; } = string.Empty;
    [ObservableProperty] public partial string Email { get; set; } = string.Empty;
    [ObservableProperty] public partial string JobTitle { get; set; } = string.Empty;
    [ObservableProperty] public partial string Username { get; set; } = string.Empty;
    [ObservableProperty] public partial string BusinessPhone { get; set; } = string.Empty;
    [ObservableProperty] public partial string HomePhone { get; set; } = string.Empty;
    [ObservableProperty] public partial string MobilePhone { get; set; } = string.Empty;
    [ObservableProperty] public partial string Address { get; set; } = string.Empty;
    [ObservableProperty] public partial string City { get; set; } = string.Empty;
    [ObservableProperty] public partial string StateProvince { get; set; } = string.Empty;
    [ObservableProperty] public partial string ZipPostalCode { get; set; } = string.Empty;
    [ObservableProperty] public partial string CountryRegion { get; set; } = string.Empty;
    [ObservableProperty] public partial string Notes { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsEnabled { get; set; } = true;

    private int _searchGeneration;
    private int? _pendingEmployeeSelectionId;
    private bool _selectionLoadRunning;
    private bool _employeeRefreshPending;
    private bool _searchRefreshPending;

    public EmployeeManagementViewModel(ProjectManagementApiClient apiClient)
    {
        this.apiClient = apiClient;
        WeakReferenceMessenger.Default.Register(this);
    }

    public Visibility BusyVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ExistingEmployeeVisibility => EmployeeId > 0 ? Visibility.Visible : Visibility.Collapsed;
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(BusyVisibility));
    partial void OnEmployeeIdChanged(int value) => OnPropertyChanged(nameof(ExistingEmployeeVisibility));
    partial void OnSelectedEmployeeChanged(EmployeeResponse? value)
    {
        if (value is not null)
        {
            _pendingEmployeeSelectionId = value.EmployeeId;
            _ = DrainSelectionLoadsAsync();
        }
    }
    partial void OnSearchTextChanged(string value) => QueueSearch();
    partial void OnIncludeInactiveChanged(bool value) => QueueSearch(immediate: true);

    [RelayCommand] public async Task LoadAsync() => await ExecuteAsync(LoadEmployeesAsync);
    [RelayCommand] private async Task SearchAsync() => await ExecuteAsync(LoadEmployeesAsync);
    [RelayCommand] private void NewEmployee() => ResetEditor("Creating a new Employee. Credentials are configured separately when authentication is enabled.");

    [RelayCommand]
    private async Task SaveEmployeeAsync() => await ExecuteAsync(async cancellationToken =>
    {
        var response = SelectedEmployee is null
            ? await apiClient.CreateEmployeeAsync(CreateRequest(), cancellationToken)
            : await apiClient.UpdateEmployeeAsync(SelectedEmployee.EmployeeId, UpdateRequest(), cancellationToken);
        Apply(response);
        await LoadEmployeesAsync(cancellationToken);
        SelectedEmployee = Employees.FirstOrDefault(employee => employee.EmployeeId == response.EmployeeId);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Employees"));
        StatusMessage = "Employee saved to the central database.";
    });

    [RelayCommand]
    private async Task DeactivateEmployeeAsync() => await ExecuteAsync(async cancellationToken =>
    {
        if (EmployeeId == 0)
            throw new ApiException(400, "Select an Employee first.");
        await apiClient.DeactivateEmployeeAsync(EmployeeId, cancellationToken);
        ResetEditor("Employee deactivated.");
        await LoadEmployeesAsync(cancellationToken);
        WeakReferenceMessenger.Default.Send(new ManagementDataChangedMessage(this, "Employees"));
    });

    public void Receive(ManagementDataChangedMessage message)
    {
        if (ReferenceEquals(message.Source, this) || message.Value != "Employees")
            return;
        if (IsBusy)
            _employeeRefreshPending = true;
        else
            _ = ExecuteAsync(LoadEmployeesAsync);
    }

    private void QueueSearch(bool immediate = false)
    {
        var generation = Interlocked.Increment(ref _searchGeneration);
        _ = RunSearchWhenSettledAsync(generation, immediate);
    }

    private async Task RunSearchWhenSettledAsync(int generation, bool immediate)
    {
        if (!immediate)
            await Task.Delay(300);
        if (generation != Volatile.Read(ref _searchGeneration))
            return;
        if (IsBusy)
            _searchRefreshPending = true;
        else
            await ExecuteAsync(LoadEmployeesAsync);
    }

    private async Task LoadEmployeesAsync(CancellationToken cancellationToken)
    {
        var selectedId = SelectedEmployee?.EmployeeId;
        Replace(await apiClient.GetEmployeesAsync(SearchText, IncludeInactive, cancellationToken));
        if (selectedId.HasValue)
        {
            SelectedEmployee = Employees.FirstOrDefault(employee => employee.EmployeeId == selectedId.Value);
            if (SelectedEmployee is null)
                ResetEditor("The selected Employee is no longer in this filtered list.");
        }
        StatusMessage = Employees.Count == 0 ? "No Employees match the current search." : $"Loaded {Employees.Count} Employee record(s).";
    }

    private async Task LoadEmployeeAsync(int employeeId)
    {
        await ExecuteAsync(async cancellationToken => Apply(await apiClient.GetEmployeeAsync(employeeId, cancellationToken)));
    }

    private async Task DrainSelectionLoadsAsync()
    {
        if (_selectionLoadRunning || IsBusy) return;
        _selectionLoadRunning = true;
        try
        {
            while (_pendingEmployeeSelectionId is { } employeeId && !IsBusy)
            {
                _pendingEmployeeSelectionId = null;
                await LoadEmployeeAsync(employeeId);
            }
        }
        finally
        {
            _selectionLoadRunning = false;
            if (_pendingEmployeeSelectionId.HasValue && !IsBusy)
                _ = DrainSelectionLoadsAsync();
        }
    }

    private CreateEmployeeRequest CreateRequest() => new()
    {
        FirstName = FirstName, LastName = LastName, Email = Email, JobTitle = JobTitle, Username = Username,
        BusinessPhone = EmptyToNull(BusinessPhone), HomePhone = EmptyToNull(HomePhone), MobilePhone = EmptyToNull(MobilePhone),
        Address = EmptyToNull(Address), City = EmptyToNull(City), StateProvince = EmptyToNull(StateProvince), ZipPostalCode = EmptyToNull(ZipPostalCode),
        CountryRegion = EmptyToNull(CountryRegion), Notes = EmptyToNull(Notes), IsEnabled = IsEnabled
    };
    private UpdateEmployeeRequest UpdateRequest() => new()
    {
        FirstName = FirstName, LastName = LastName, Email = Email, JobTitle = JobTitle, Username = Username,
        BusinessPhone = EmptyToNull(BusinessPhone), HomePhone = EmptyToNull(HomePhone), MobilePhone = EmptyToNull(MobilePhone),
        Address = EmptyToNull(Address), City = EmptyToNull(City), StateProvince = EmptyToNull(StateProvince), ZipPostalCode = EmptyToNull(ZipPostalCode),
        CountryRegion = EmptyToNull(CountryRegion), Notes = EmptyToNull(Notes), IsEnabled = IsEnabled
    };
    private void Apply(EmployeeResponse employee)
    {
        EmployeeId = employee.EmployeeId; FirstName = employee.FirstName; LastName = employee.LastName; Email = employee.Email;
        JobTitle = employee.JobTitle; Username = employee.Username; BusinessPhone = employee.BusinessPhone ?? string.Empty;
        HomePhone = employee.HomePhone ?? string.Empty; MobilePhone = employee.MobilePhone ?? string.Empty; Address = employee.Address ?? string.Empty;
        City = employee.City ?? string.Empty; StateProvince = employee.StateProvince ?? string.Empty; ZipPostalCode = employee.ZipPostalCode ?? string.Empty;
        CountryRegion = employee.CountryRegion ?? string.Empty; Notes = employee.Notes ?? string.Empty; IsEnabled = employee.IsEnabled;
    }
    private void ResetEditor(string message)
    {
        SelectedEmployee = null; EmployeeId = 0; FirstName = LastName = Email = JobTitle = Username = BusinessPhone = HomePhone = MobilePhone = Address = City = StateProvince = ZipPostalCode = CountryRegion = Notes = string.Empty; IsEnabled = true; StatusMessage = message;
    }
    private async Task ExecuteAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        try { await action(CancellationToken.None); }
        catch (ApiException exception) { StatusMessage = exception.Message; }
        catch (HttpRequestException) { StatusMessage = "The API is unreachable. No Employee changes were saved."; }
        catch (Exception exception) { Desktop.DesktopDiagnostics.Write(exception, "Employee management"); StatusMessage = "Employee operation failed. Check the local diagnostic log."; }
        finally
        {
            IsBusy = false;
            if (_pendingEmployeeSelectionId.HasValue)
                _ = DrainSelectionLoadsAsync();
            else if (_employeeRefreshPending)
            {
                _employeeRefreshPending = false;
                _ = ExecuteAsync(LoadEmployeesAsync);
            }
            else if (_searchRefreshPending)
            {
                _searchRefreshPending = false;
                _ = ExecuteAsync(LoadEmployeesAsync);
            }
        }
    }
    private void Replace(IEnumerable<EmployeeResponse> values) { Employees.Clear(); foreach (var value in values) Employees.Add(value); }
    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
