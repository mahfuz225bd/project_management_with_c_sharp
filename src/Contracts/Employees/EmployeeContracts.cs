using ProjectManagement.Contracts.Authentication;

namespace ProjectManagement.Contracts.Employees;

/// <summary>Public employee profile returned by the API; password hashes and security metadata are excluded.</summary>
public sealed record EmployeeResponse(
    int EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    string JobTitle,
    string? BusinessPhone,
    string? HomePhone,
    string? MobilePhone,
    string? Address,
    string? City,
    string? StateProvince,
    string? ZipPostalCode,
    string? CountryRegion,
    string? Notes,
    string Username,
    RoleName Role);
