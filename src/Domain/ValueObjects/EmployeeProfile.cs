using System.Diagnostics.CodeAnalysis;

namespace ProjectManagement.Domain.ValueObjects;

/// <summary>Validated employee contact and profile data.</summary>
public sealed record EmployeeProfile
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required string JobTitle { get; init; }
    public string? BusinessPhone { get; init; }
    public string? HomePhone { get; init; }
    public string? MobilePhone { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? StateProvince { get; init; }
    public string? ZipPostalCode { get; init; }
    public string? CountryRegion { get; init; }
    public string? Notes { get; init; }

    /// <summary>Validates values against the lengths and required fields in the baseline schema.</summary>
    public void Validate()
    {
        Require(FirstName, nameof(FirstName), 255);
        Require(LastName, nameof(LastName), 255);
        Require(Email, nameof(Email), 320);
        Require(JobTitle, nameof(JobTitle), 25);
        ValidateOptional(BusinessPhone, nameof(BusinessPhone), 15);
        ValidateOptional(HomePhone, nameof(HomePhone), 15);
        ValidateOptional(MobilePhone, nameof(MobilePhone), 15);
        ValidateOptional(City, nameof(City), 50);
        ValidateOptional(StateProvince, nameof(StateProvince), 50);
        ValidateOptional(ZipPostalCode, nameof(ZipPostalCode), 10);
        ValidateOptional(CountryRegion, nameof(CountryRegion), 50);
        ValidateOptional(Notes, nameof(Notes), null);
    }

    private static void Require([NotNull] string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException($"{field} is required.");

        if (value.Length > maxLength)
            throw new DomainValidationException($"{field} must be at most {maxLength} characters.");
    }

    private static void ValidateOptional(string? value, string field, int? maxLength)
    {
        if (value is null)
            return;

        if (maxLength.HasValue && value.Length > maxLength.Value)
            throw new DomainValidationException($"{field} must be at most {maxLength.Value} characters.");
    }
}
