namespace ProjectManagement.Domain;

/// <summary>Raised when a domain value cannot satisfy an invariant.</summary>
public sealed class DomainValidationException(string message) : Exception(message);
