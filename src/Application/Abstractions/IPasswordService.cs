namespace ProjectManagement.Application.Abstractions;

/// <summary>Trusted password hashing boundary; plaintext is accepted only transiently in process memory.</summary>
public interface IPasswordService
{
    string Hash(string password);
    PasswordVerificationResult Verify(string storedHash, string providedPassword);
}

/// <summary>Result of a password verification attempt.</summary>
public enum PasswordVerificationResult
{
    Failed,
    Succeeded,
    SucceededNeedsRehash
}
