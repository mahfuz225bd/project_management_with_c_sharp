using Microsoft.AspNetCore.Identity;
using ProjectManagement.Application.Abstractions;
using IdentityPasswordVerificationResult = Microsoft.AspNetCore.Identity.PasswordVerificationResult;
using ApplicationPasswordVerificationResult = ProjectManagement.Application.Abstractions.PasswordVerificationResult;

namespace ProjectManagement.Server.Infrastructure.Security;

/// <summary>ASP.NET Core Identity password hashing adapter with no password persistence outside the central hash.</summary>
public sealed class IdentityPasswordService : IPasswordService
{
    private readonly PasswordHasher<PasswordSubject> _hasher = new();
    private readonly PasswordSubject _subject = new();

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        return _hasher.HashPassword(_subject, password);
    }

    public ApplicationPasswordVerificationResult Verify(string storedHash, string providedPassword) =>
        _hasher.VerifyHashedPassword(_subject, storedHash, providedPassword) switch
        {
            IdentityPasswordVerificationResult.Success => ApplicationPasswordVerificationResult.Succeeded,
            IdentityPasswordVerificationResult.SuccessRehashNeeded => ApplicationPasswordVerificationResult.SucceededNeedsRehash,
            _ => ApplicationPasswordVerificationResult.Failed
        };

    private sealed class PasswordSubject { }
}
