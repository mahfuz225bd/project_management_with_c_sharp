using System.ComponentModel.DataAnnotations;

namespace ProjectManagement.Contracts.Authentication;

/// <summary>The two roles exposed by the API contract.</summary>
public enum RoleName
{
    Employee,
    Administrator
}

/// <summary>Authentication stages returned without exposing security metadata.</summary>
public enum AuthenticationStage
{
    Rejected,
    MfaRequired,
    MfaEnrollmentRequired,
    Authenticated
}

/// <summary>Credentials for the first authentication step.</summary>
public sealed record SignInRequest
{
    [Required, MaxLength(255)]
    public required string Username { get; init; }

    [Required, MinLength(12), MaxLength(256)]
    public required string Password { get; init; }

    [RegularExpression("^[0-9]{6}$")]
    public string? MfaCode { get; init; }
}

/// <summary>Safe authentication result; tokens are only returned after all approved checks pass.</summary>
public sealed record SignInResponse(
    AuthenticationStage Stage,
    string Message,
    string? AccessToken,
    DateTimeOffset? ExpiresAt,
    int? EmployeeId,
    RoleName? Role);

/// <summary>Request used by the one-time administrator bootstrap flow.</summary>
public sealed record BootstrapAdministratorRequest
{
    [Required, MaxLength(255)]
    public required string Username { get; init; }

    [Required, MinLength(12), MaxLength(256)]
    public required string Password { get; init; }

    [Required, EmailAddress, MaxLength(320)]
    public required string Email { get; init; }

    [Required, MaxLength(255)]
    public required string FirstName { get; init; }

    [Required, MaxLength(255)]
    public required string LastName { get; init; }
}

/// <summary>Reports whether the reserved bootstrap account already exists.</summary>
public sealed record BootstrapStatusResponse(bool IsAvailable, string Message);
