using Microsoft.AspNetCore.Http.HttpResults;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Authentication;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Server.Endpoints;

/// <summary>Employee directory and profile management endpoints. Credential management is intentionally excluded.</summary>
public static class EmployeeDirectoryEndpoints
{
    public static void MapEmployeeDirectoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/employees").WithTags("Employees");

        group.MapGet("/", async Task<Ok<IReadOnlyList<EmployeeResponse>>> (string? search, bool includeInactive, EmployeeManagementService service, CancellationToken cancellationToken) =>
                TypedResults.Ok(await service.GetAllAsync(search, includeInactive, cancellationToken)))
            .WithName("GetEmployees").WithSummary("List employees with optional search and inactive records").Produces<IReadOnlyList<EmployeeResponse>>();

        group.MapGet("/active", async Task<Ok<IReadOnlyList<EmployeeResponse>>> (IEmployeeRepository employees, CancellationToken cancellationToken) =>
            TypedResults.Ok<IReadOnlyList<EmployeeResponse>>((await employees.GetActiveAsync(cancellationToken)).Select(ToResponse).ToArray()))
            .WithName("GetActiveEmployees").WithSummary("List active employees for Project and Task selectors").Produces<IReadOnlyList<EmployeeResponse>>();

        group.MapGet("/{employeeId:int}", async Task<Results<Ok<EmployeeResponse>, NotFound>> (int employeeId, EmployeeManagementService service, CancellationToken cancellationToken) =>
        {
            try { return TypedResults.Ok(await service.GetAsync(employeeId, cancellationToken)); }
            catch (KeyNotFoundException) { return TypedResults.NotFound(); }
        }).WithName("GetEmployee").WithSummary("Get an employee profile").Produces<EmployeeResponse>().Produces(StatusCodes.Status404NotFound);

        group.MapPost("/", async Task<Created<EmployeeResponse>> (CreateEmployeeRequest request, EmployeeManagementService service, CancellationToken cancellationToken) =>
        {
            var employee = await service.CreateAsync(request, cancellationToken);
            return TypedResults.Created($"/api/employees/{employee.EmployeeId}", employee);
        }).WithName("CreateEmployee").WithSummary("Create an employee profile without credentials").Produces<EmployeeResponse>(StatusCodes.Status201Created);

        group.MapPut("/{employeeId:int}", async Task<Ok<EmployeeResponse>> (int employeeId, UpdateEmployeeRequest request, EmployeeManagementService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.UpdateAsync(employeeId, request, cancellationToken)))
            .WithName("UpdateEmployee").WithSummary("Update employee data or reactivate an employee").Produces<EmployeeResponse>();

        group.MapDelete("/{employeeId:int}", async Task<NoContent> (int employeeId, EmployeeManagementService service, CancellationToken cancellationToken) =>
        {
            await service.DeactivateAsync(employeeId, cancellationToken);
            return TypedResults.NoContent();
        }).WithName("DeactivateEmployee").WithSummary("Safely deactivate an unreferenced employee").Produces(StatusCodes.Status204NoContent);
    }

    private static EmployeeResponse ToResponse(Employee employee) => new(employee.EmployeeId, employee.Profile.FirstName, employee.Profile.LastName,
        employee.Profile.Email, employee.Profile.JobTitle, employee.Profile.BusinessPhone, employee.Profile.HomePhone, employee.Profile.MobilePhone,
        employee.Profile.Address, employee.Profile.City, employee.Profile.StateProvince, employee.Profile.ZipPostalCode, employee.Profile.CountryRegion,
        employee.Profile.Notes, employee.Username, employee.Role == UserRole.Administrator ? RoleName.Administrator : RoleName.Employee, employee.IsEnabled);
}
