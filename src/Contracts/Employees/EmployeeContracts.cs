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
    RoleName Role,
    bool IsEnabled)
{
    public string DisplayName => $"{FirstName} {LastName} ({Username})";
}

/// <summary>Values used to create an employee profile. Credentials are intentionally not managed by this contract.</summary>
public sealed record CreateEmployeeRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(255)] public required string FirstName { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(255)] public required string LastName { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress, System.ComponentModel.DataAnnotations.MaxLength(320)] public required string Email { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(25)] public required string JobTitle { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(255)] public required string Username { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(15)] public string? BusinessPhone { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(15)] public string? HomePhone { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(15)] public string? MobilePhone { get; init; }
    public string? Address { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(50)] public string? City { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(50)] public string? StateProvince { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(10)] public string? ZipPostalCode { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(50)] public string? CountryRegion { get; init; }
    public string? Notes { get; init; }
    public bool IsEnabled { get; init; } = true;
}

/// <summary>Values used to edit an employee profile without changing credentials.</summary>
public sealed record UpdateEmployeeRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(255)] public required string FirstName { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(255)] public required string LastName { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress, System.ComponentModel.DataAnnotations.MaxLength(320)] public required string Email { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(25)] public required string JobTitle { get; init; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(255)] public required string Username { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(15)] public string? BusinessPhone { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(15)] public string? HomePhone { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(15)] public string? MobilePhone { get; init; }
    public string? Address { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(50)] public string? City { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(50)] public string? StateProvince { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(10)] public string? ZipPostalCode { get; init; }
    [System.ComponentModel.DataAnnotations.MaxLength(50)] public string? CountryRegion { get; init; }
    public string? Notes { get; init; }
    public bool IsEnabled { get; init; }
}
