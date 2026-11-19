using System.ComponentModel.DataAnnotations;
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

/// <summary>Profile fields that an authorized actor may update.</summary>
public sealed record UpdateEmployeeProfileRequest
{
    [Required, MaxLength(255)] public required string FirstName { get; init; }
    [Required, MaxLength(255)] public required string LastName { get; init; }
    [Required, EmailAddress, MaxLength(320)] public required string Email { get; init; }
    [Required, MaxLength(25)] public required string JobTitle { get; init; }
    [MaxLength(15)] public string? BusinessPhone { get; init; }
    [MaxLength(15)] public string? HomePhone { get; init; }
    [MaxLength(15)] public string? MobilePhone { get; init; }
    public string? Address { get; init; }
    [MaxLength(50)] public string? City { get; init; }
    [MaxLength(50)] public string? StateProvince { get; init; }
    [MaxLength(10)] public string? ZipPostalCode { get; init; }
    [MaxLength(50)] public string? CountryRegion { get; init; }
    public string? Notes { get; init; }
}

/// <summary>Request for a dedicated username change operation.</summary>
public sealed record ChangeUsernameRequest
{
    [Required, MinLength(3), MaxLength(255)]
    public required string Username { get; init; }
}

/// <summary>Request for a dedicated password change operation.</summary>
public sealed record ChangePasswordRequest
{
    [Required, MinLength(12), MaxLength(256)]
    public required string CurrentPassword { get; init; }

    [Required, MinLength(12), MaxLength(256)]
    public required string NewPassword { get; init; }
}
