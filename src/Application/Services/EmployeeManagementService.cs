using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application;
using ProjectManagement.Contracts.Authentication;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Domain;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Application.Services;

/// <summary>Employee directory CRUD that deliberately excludes authentication and credential management.</summary>
public sealed class EmployeeManagementService(IEmployeeRepository employees)
{
    public async Task<IReadOnlyList<EmployeeResponse>> GetAllAsync(string? search, bool includeInactive, CancellationToken cancellationToken) =>
        (await employees.GetPageAsync(search, includeInactive, cancellationToken)).Select(ToResponse).ToArray();

    public async Task<EmployeeResponse> GetAsync(int employeeId, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(employeeId, cancellationToken) ?? throw new KeyNotFoundException("Employee was not found.");
        return ToResponse(employee);
    }

    public async Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var profile = ToProfile(request);
        await EnsureUniqueAsync(request.Username, request.Email, null, cancellationToken);
        // The baseline schema requires a non-null password_hash. Login is disabled, so this is an opaque, non-login marker,
        // never returned or logged; a future dedicated credential workflow must replace it before authentication is enabled.
        var employee = new Employee(0, profile, NormalizeUsername(request.Username), $"!credentials-not-configured:{Guid.NewGuid():N}", UserRole.Employee, request.IsEnabled);
        var id = await employees.CreateAsync(employee, cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<EmployeeResponse> UpdateAsync(int employeeId, UpdateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var existing = await employees.GetByIdAsync(employeeId, cancellationToken) ?? throw new KeyNotFoundException("Employee was not found.");
        var profile = ToProfile(request);
        if (employeeId == Employee.ReservedAdministratorId && existing.IsEnabled && !request.IsEnabled)
            throw new InvalidOperationException("The reserved Administrator cannot be deactivated from Employee Management.");
        await EnsureUniqueAsync(request.Username, request.Email, employeeId, cancellationToken);
        if (existing.IsEnabled && !request.IsEnabled && await employees.HasProjectOrTaskReferencesAsync(employeeId, cancellationToken))
            throw new InvalidOperationException("The Employee cannot be deactivated while referenced by Projects or Tasks. Reassign dependent records first.");

        if (!await employees.UpdateManagementDataAsync(employeeId, profile, NormalizeUsername(request.Username), request.IsEnabled, cancellationToken))
            throw new KeyNotFoundException("Employee was not found.");
        return await GetAsync(employeeId, cancellationToken);
    }

    public async Task DeactivateAsync(int employeeId, CancellationToken cancellationToken)
    {
        var existing = await employees.GetByIdAsync(employeeId, cancellationToken) ?? throw new KeyNotFoundException("Employee was not found.");
        if (employeeId == Employee.ReservedAdministratorId)
            throw new InvalidOperationException("The reserved Administrator cannot be deactivated from Employee Management.");
        if (await employees.HasProjectOrTaskReferencesAsync(employeeId, cancellationToken))
            throw new InvalidOperationException("The Employee cannot be deactivated while referenced by Projects or Tasks. Reassign dependent records first.");
        if (existing.IsEnabled)
            await employees.SetEnabledAsync(employeeId, false, cancellationToken);
    }

    private static string NormalizeUsername(string username) => string.IsNullOrWhiteSpace(username)
        ? throw new DomainValidationException("Username is required.") : username.Trim();

    private async Task EnsureUniqueAsync(string username, string email, int? currentEmployeeId, CancellationToken cancellationToken)
    {
        var matchingUsername = await employees.GetByUsernameAsync(NormalizeUsername(username), cancellationToken);
        if (matchingUsername is not null && matchingUsername.EmployeeId != currentEmployeeId)
            throw new DomainValidationException("Username is already in use.");
        var matchingEmail = await employees.GetByEmailAsync(email.Trim(), cancellationToken);
        if (matchingEmail is not null && matchingEmail.EmployeeId != currentEmployeeId)
            throw new DomainValidationException("Email address is already in use.");
    }

    private static EmployeeProfile ToProfile(CreateEmployeeRequest request) => new()
    {
        FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), Email = request.Email.Trim(), JobTitle = request.JobTitle.Trim(),
        BusinessPhone = TrimOrNull(request.BusinessPhone), HomePhone = TrimOrNull(request.HomePhone), MobilePhone = TrimOrNull(request.MobilePhone),
        Address = TrimOrNull(request.Address), City = TrimOrNull(request.City), StateProvince = TrimOrNull(request.StateProvince),
        ZipPostalCode = TrimOrNull(request.ZipPostalCode), CountryRegion = TrimOrNull(request.CountryRegion), Notes = TrimOrNull(request.Notes)
    };

    private static EmployeeProfile ToProfile(UpdateEmployeeRequest request) => new()
    {
        FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), Email = request.Email.Trim(), JobTitle = request.JobTitle.Trim(),
        BusinessPhone = TrimOrNull(request.BusinessPhone), HomePhone = TrimOrNull(request.HomePhone), MobilePhone = TrimOrNull(request.MobilePhone),
        Address = TrimOrNull(request.Address), City = TrimOrNull(request.City), StateProvince = TrimOrNull(request.StateProvince),
        ZipPostalCode = TrimOrNull(request.ZipPostalCode), CountryRegion = TrimOrNull(request.CountryRegion), Notes = TrimOrNull(request.Notes)
    };

    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static EmployeeResponse ToResponse(Employee employee) => new(employee.EmployeeId, employee.Profile.FirstName, employee.Profile.LastName,
        employee.Profile.Email, employee.Profile.JobTitle, employee.Profile.BusinessPhone, employee.Profile.HomePhone, employee.Profile.MobilePhone,
        employee.Profile.Address, employee.Profile.City, employee.Profile.StateProvince, employee.Profile.ZipPostalCode, employee.Profile.CountryRegion,
        employee.Profile.Notes, employee.Username, employee.Role == UserRole.Administrator ? RoleName.Administrator : RoleName.Employee, employee.IsEnabled);
}
