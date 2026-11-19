using ProjectManagement.Contracts.Authentication;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Coordinates credential verification and mandatory MFA gating.</summary>
public interface IAuthenticationService
{
    Task<SignInResponse> SignInAsync(SignInRequest request, CancellationToken cancellationToken);
}
