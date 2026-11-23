using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Domain.Entities;

/// <summary>The two roles approved for the first release.</summary>
public enum UserRole
{
    Employee,
    Administrator
}

/// <summary>Central employee record with security values kept inside the trusted backend.</summary>
public sealed class Employee
{
    public const int ReservedAdministratorId = 0;

    public Employee(
        int employeeId,
        EmployeeProfile profile,
        string username,
        string passwordHash,
        UserRole role,
        bool isEnabled = true)
    {
        if (employeeId < ReservedAdministratorId)
            throw new DomainValidationException("Employee ID cannot be negative.");

        if (string.IsNullOrWhiteSpace(username) || username.Length > 255)
            throw new DomainValidationException("Username is required and must be at most 255 characters.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainValidationException("A password hash is required.");

        profile.Validate();
        EmployeeId = employeeId;
        Profile = profile;
        Username = username.Trim();
        PasswordHash = passwordHash;
        Role = role;
        IsEnabled = isEnabled;
    }

    public int EmployeeId { get; }
    public EmployeeProfile Profile { get; private set; }
    public string Username { get; private set; }
    public string PasswordHash { get; private set; }
    public UserRole Role { get; private set; }
    public bool IsEnabled { get; private set; }

    public void UpdateProfile(EmployeeProfile profile)
    {
        profile.Validate();
        Profile = profile;
    }

    public void ChangeUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length > 255)
            throw new DomainValidationException("Username is required and must be at most 255 characters.");

        Username = username.Trim();
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainValidationException("A password hash is required.");

        PasswordHash = passwordHash;
    }

    public void ChangeRole(UserRole role) => Role = role;

    public void SetEnabled(bool isEnabled) => IsEnabled = isEnabled;
}
