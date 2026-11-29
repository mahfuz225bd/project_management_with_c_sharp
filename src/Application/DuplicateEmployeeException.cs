namespace ProjectManagement.Application;

/// <summary>Indicates an employee username or email conflicts with an existing record.</summary>
public sealed class DuplicateEmployeeException : Exception
{
    public DuplicateEmployeeException() : base("An Employee with that username or email already exists.") { }
}
