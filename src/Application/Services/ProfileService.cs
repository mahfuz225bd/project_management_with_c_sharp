using ProjectManagement.Application.Abstractions;
using ProjectManagement.Contracts.Authentication;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Application.Services;

/// <summary>Application use cases for the profile flows approved by the current requirements.</summary>
public sealed class ProfileService(IEmployeeRepository employees)
{
    public async Task<EmployeeResponse> GetAsync(
        int actorEmployeeId,
        UserRole actorRole,
        int targetEmployeeId,
        CancellationToken cancellationToken)
    {
        EnsureProfileAccess(actorRole, actorEmployeeId, targetEmployeeId, false);
        var employee = await employees.GetByIdAsync(targetEmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException("Employee was not found.");
        return ToResponse(employee);
    }

    public async Task<EmployeeResponse> UpdateAsync(
        int actorEmployeeId,
        UserRole actorRole,
        int targetEmployeeId,
        UpdateEmployeeProfileRequest request,
        CancellationToken cancellationToken)
    {
        EnsureProfileAccess(actorRole, actorEmployeeId, targetEmployeeId, true);
        var profile = new EmployeeProfile
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            JobTitle = request.JobTitle.Trim(),
            BusinessPhone = request.BusinessPhone,
            HomePhone = request.HomePhone,
            MobilePhone = request.MobilePhone,
            Address = request.Address,
            City = request.City,
            StateProvince = request.StateProvince,
            ZipPostalCode = request.ZipPostalCode,
            CountryRegion = request.CountryRegion,
            Notes = request.Notes
        };
        profile.Validate();
        await employees.UpdateProfileAsync(targetEmployeeId, profile, cancellationToken);
        var updated = await employees.GetByIdAsync(targetEmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException("Employee was not found after update.");
        return ToResponse(updated);
    }

    private static void EnsureProfileAccess(UserRole actorRole, int actorEmployeeId, int targetEmployeeId, bool update)
    {
        var allowed = update
            ? AuthorizationService.CanUpdateEmployeeProfile(actorRole, actorEmployeeId, targetEmployeeId)
            : AuthorizationService.CanReadEmployeeProfile(actorRole, actorEmployeeId, targetEmployeeId);

        if (!allowed)
            throw new UnauthorizedAccessException("You are not allowed to access this employee profile.");
    }

    private static EmployeeResponse ToResponse(Employee employee) => new(
        employee.EmployeeId,
        employee.Profile.FirstName,
        employee.Profile.LastName,
        employee.Profile.Email,
        employee.Profile.JobTitle,
        employee.Profile.BusinessPhone,
        employee.Profile.HomePhone,
        employee.Profile.MobilePhone,
        employee.Profile.Address,
        employee.Profile.City,
        employee.Profile.StateProvince,
        employee.Profile.ZipPostalCode,
        employee.Profile.CountryRegion,
        employee.Profile.Notes,
        employee.Username,
        employee.Role == UserRole.Administrator ? RoleName.Administrator : RoleName.Employee);
}
