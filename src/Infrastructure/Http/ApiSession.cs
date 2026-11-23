namespace ProjectManagement.Infrastructure.Http;

/// <summary>Temporary local actor while login is absent; all desktop requests currently act as Administrator ID 0.</summary>
public sealed class ApiSession
{
    private readonly int _employeeId;
    private readonly ProjectManagement.Contracts.Authentication.RoleName _role = ProjectManagement.Contracts.Authentication.RoleName.Administrator;

    public ApiSession() => _employeeId = 0;

    public int? EmployeeId => _employeeId;
    public ProjectManagement.Contracts.Authentication.RoleName? Role => _role;
}
