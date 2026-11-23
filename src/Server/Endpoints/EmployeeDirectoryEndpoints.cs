using Microsoft.AspNetCore.Http.HttpResults;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Contracts.Employees;

namespace ProjectManagement.Server.Endpoints;

/// <summary>Authorized active-employee directory used by Project and Task selectors.</summary>
public static class EmployeeDirectoryEndpoints
{
    public static void MapEmployeeDirectoryEndpoints(this WebApplication app)
    {
        app.MapGet("/api/employees/active", async Task<Ok<IReadOnlyList<EmployeeResponse>>> (IEmployeeRepository employees, CancellationToken cancellationToken) =>
        {
            var rows = await employees.GetActiveAsync(cancellationToken);
            return TypedResults.Ok<IReadOnlyList<EmployeeResponse>>(rows.Select(employee => new EmployeeResponse(
                employee.EmployeeId, employee.Profile.FirstName, employee.Profile.LastName, employee.Profile.Email,
                employee.Profile.JobTitle, employee.Profile.BusinessPhone, employee.Profile.HomePhone, employee.Profile.MobilePhone,
                employee.Profile.Address, employee.Profile.City, employee.Profile.StateProvince, employee.Profile.ZipPostalCode,
                employee.Profile.CountryRegion, employee.Profile.Notes, employee.Username,
                employee.Role == ProjectManagement.Domain.Entities.UserRole.Administrator ? ProjectManagement.Contracts.Authentication.RoleName.Administrator : ProjectManagement.Contracts.Authentication.RoleName.Employee)).ToArray());
        }).WithTags("Employees").WithName("GetActiveEmployees").WithSummary("List active employees for authorized assignment controls").Produces<IReadOnlyList<EmployeeResponse>>();
    }
}
