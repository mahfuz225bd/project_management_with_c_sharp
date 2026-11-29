using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Persistence boundary for employees. Implementations own provider-specific SQL.</summary>
public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(int employeeId, CancellationToken cancellationToken);
    Task<Employee?> GetByUsernameAsync(string username, CancellationToken cancellationToken);
    Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    Task<IReadOnlyList<Employee>> GetPageAsync(string? search, bool includeInactive, CancellationToken cancellationToken);
    Task<IReadOnlyList<Employee>> GetActiveAsync(CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int employeeId, CancellationToken cancellationToken);
    Task<bool> IsEnabledAsync(int employeeId, CancellationToken cancellationToken);
    Task<int> CountAdministratorAccountsAsync(CancellationToken cancellationToken);
    Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken);
    Task<bool> UpdateManagementDataAsync(int employeeId, ProjectManagement.Domain.ValueObjects.EmployeeProfile profile, string username, bool isEnabled, CancellationToken cancellationToken);
    Task UpdateProfileAsync(int employeeId, ProjectManagement.Domain.ValueObjects.EmployeeProfile profile, CancellationToken cancellationToken);
    Task UpdateUsernameAsync(int employeeId, string username, CancellationToken cancellationToken);
    Task SetEnabledAsync(int employeeId, bool isEnabled, CancellationToken cancellationToken);
    Task<bool> HasProjectOrTaskReferencesAsync(int employeeId, CancellationToken cancellationToken);
    Task UpdatePasswordHashAsync(int employeeId, string passwordHash, CancellationToken cancellationToken);
}
