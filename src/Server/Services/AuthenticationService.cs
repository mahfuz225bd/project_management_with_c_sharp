using ProjectManagement.Application.Abstractions;
using ProjectManagement.Contracts.Authentication;

namespace ProjectManagement.Server.Services;

/// <summary>Verifies credentials without issuing a session until mandatory MFA storage and verification are approved.</summary>
public sealed class AuthenticationService(IEmployeeRepository employees, IPasswordService passwords) : IAuthenticationService
{
    public async Task<SignInResponse> SignInAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByUsernameAsync(request.Username.Trim(), cancellationToken);
        var verification = employee is null
            ? PasswordVerificationResult.Failed
            : passwords.Verify(employee.PasswordHash, request.Password);

        if (verification == PasswordVerificationResult.Failed)
        {
            return new SignInResponse(
                AuthenticationStage.Rejected,
                "The username or password is incorrect.",
                null,
                null,
                null,
                null);
        }

        // TOTP is mandatory by ADR 001. The baseline schema has no enrollment/secret state,
        // so this stage intentionally refuses to mint a session rather than bypassing MFA.
        return new SignInResponse(
            AuthenticationStage.MfaEnrollmentRequired,
            "MFA enrollment is required before this account can sign in.",
            null,
            null,
            employee!.EmployeeId,
            employee.Role == Domain.Entities.UserRole.Administrator ? RoleName.Administrator : RoleName.Employee);
    }
}
