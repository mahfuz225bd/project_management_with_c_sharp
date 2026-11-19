using ProjectManagement.Application.Abstractions;
using ProjectManagement.Contracts.Authentication;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Application.Services;

/// <summary>Safe first-install bootstrap use case using the reserved administrator ID convention.</summary>
public sealed class BootstrapService(IEmployeeRepository employees, IPasswordService passwords)
{
    public async Task<BootstrapStatusResponse> GetStatusAsync(CancellationToken cancellationToken)
    {
        var exists = await employees.ExistsAsync(Employee.ReservedAdministratorId, cancellationToken);
        return exists
            ? new BootstrapStatusResponse(false, "Administrator bootstrap has already been completed.")
            : new BootstrapStatusResponse(true, "Administrator bootstrap is available.");
    }

    public async Task<BootstrapStatusResponse> CreateAsync(
        BootstrapAdministratorRequest request,
        CancellationToken cancellationToken)
    {
        if (await employees.ExistsAsync(Employee.ReservedAdministratorId, cancellationToken))
            throw new InvalidOperationException("Administrator bootstrap has already been completed.");

        var profile = new EmployeeProfile
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            JobTitle = "Administrator"
        };
        var employee = new Employee(
            Employee.ReservedAdministratorId,
            profile,
            request.Username.Trim(),
            passwords.Hash(request.Password),
            UserRole.Administrator);
        await employees.CreateAsync(employee, cancellationToken);
        return new BootstrapStatusResponse(false, "Administrator bootstrap completed. MFA enrollment is required before sign-in.");
    }
}
