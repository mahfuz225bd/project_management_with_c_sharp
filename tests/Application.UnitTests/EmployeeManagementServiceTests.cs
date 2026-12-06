using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Employees;
using ProjectManagement.Domain;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.ValueObjects;

namespace Application.UnitTests;

public sealed class EmployeeManagementServiceTests
{
    [Fact]
    public async Task CreateCanBeReadByIdListedAndSearchedWithoutManagingCredentials()
    {
        var repository = new FakeEmployeeRepository();
        var service = new EmployeeManagementService(repository);

        var created = await service.CreateAsync(Request("new.employee", "new.employee@example.test"), CancellationToken.None);

        Assert.Equal(1, created.EmployeeId);
        Assert.Equal("new.employee", created.Username);
        Assert.True(created.IsEnabled);
        Assert.NotNull(repository.Created?.PasswordHash);
        Assert.StartsWith("!credentials-not-configured:", repository.Created!.PasswordHash, StringComparison.Ordinal);
        Assert.Equal(created, await service.GetAsync(created.EmployeeId, CancellationToken.None));
        Assert.Single(await service.GetAllAsync("new.employee", includeInactive: false, CancellationToken.None));
        Assert.Single(await service.GetAllAsync("New Employee", includeInactive: false, CancellationToken.None));
        Assert.Empty(await service.GetAllAsync("not-found", includeInactive: true, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAndUpdatePersistBothFalseAndTrueActivityStates()
    {
        var repository = new FakeEmployeeRepository();
        var service = new EmployeeManagementService(repository);
        var created = await service.CreateAsync(new CreateEmployeeRequest
        {
            FirstName = "Inactive", LastName = "New", Email = "inactive@example.test", JobTitle = "Analyst", Username = "inactive", IsEnabled = false
        }, CancellationToken.None);

        Assert.False(created.IsEnabled);
        Assert.Empty(await service.GetAllAsync(null, includeInactive: false, CancellationToken.None));
        Assert.False((await service.GetAllAsync(null, includeInactive: true, CancellationToken.None)).Single().IsEnabled);

        var reactivated = await service.UpdateAsync(created.EmployeeId, new UpdateEmployeeRequest
        {
            FirstName = created.FirstName, LastName = created.LastName, Email = created.Email, JobTitle = created.JobTitle,
            Username = created.Username, IsEnabled = true
        }, CancellationToken.None);
        Assert.True(reactivated.IsEnabled);
        Assert.Single(await service.GetAllAsync(null, includeInactive: false, CancellationToken.None));

        var deactivated = await service.UpdateAsync(created.EmployeeId, new UpdateEmployeeRequest
        {
            FirstName = reactivated.FirstName, LastName = reactivated.LastName, Email = reactivated.Email, JobTitle = reactivated.JobTitle,
            Username = reactivated.Username, IsEnabled = false
        }, CancellationToken.None);
        Assert.False(deactivated.IsEnabled);
        Assert.Empty(await service.GetAllAsync(null, includeInactive: false, CancellationToken.None));
    }

    [Fact]
    public async Task DuplicateEmailIsRejectedBeforeCreate()
    {
        var repository = new FakeEmployeeRepository();
        await repository.CreateAsync(Employee(4, "existing", "existing@example.test"), CancellationToken.None);
        var service = new EmployeeManagementService(repository);

        await Assert.ThrowsAsync<DomainValidationException>(() => service.CreateAsync(Request("new", "existing@example.test"), CancellationToken.None));
    }

    [Fact]
    public async Task DuplicateUsernameIsRejectedBeforeCreate()
    {
        var repository = new FakeEmployeeRepository();
        repository.Add(Employee(1, "existing", "existing@example.test"));
        var service = new EmployeeManagementService(repository);

        await Assert.ThrowsAsync<DomainValidationException>(() => service.CreateAsync(Request("existing", "new@example.test"), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateCanReactivateAndPersistsAllEditableFields()
    {
        var repository = new FakeEmployeeRepository();
        repository.Add(Employee(1, "employee", "employee@example.test", enabled: false));
        var service = new EmployeeManagementService(repository);
        var request = new UpdateEmployeeRequest
        {
            FirstName = "Updated", LastName = "Person", Email = "updated@example.test", JobTitle = "Lead", Username = "updated",
            BusinessPhone = "111", HomePhone = "222", MobilePhone = "333", Address = "Address", City = "City",
            StateProvince = "Region", ZipPostalCode = "ZIP", CountryRegion = "Country", Notes = "Note", IsEnabled = true
        };

        var updated = await service.UpdateAsync(1, request, CancellationToken.None);

        Assert.Equal("Updated", updated.FirstName);
        Assert.Equal("updated", updated.Username);
        Assert.Equal("222", updated.HomePhone);
        Assert.Equal("Address", updated.Address);
        Assert.Equal("Region", updated.StateProvince);
        Assert.Equal("ZIP", updated.ZipPostalCode);
        Assert.Equal("Country", updated.CountryRegion);
        Assert.True(updated.IsEnabled);
    }

    [Fact]
    public async Task DeactivateRemovesRecordFromActiveListButPreservesItInInactiveList()
    {
        var repository = new FakeEmployeeRepository();
        repository.Add(Employee(1, "employee", "employee@example.test"));
        var service = new EmployeeManagementService(repository);

        await service.DeactivateAsync(1, CancellationToken.None);

        Assert.Empty(await service.GetAllAsync(null, includeInactive: false, CancellationToken.None));
        Assert.False((await service.GetAllAsync(null, includeInactive: true, CancellationToken.None)).Single().IsEnabled);
    }

    [Fact]
    public async Task ReservedAdministratorCannotBeDeactivatedByDeleteOrUpdate()
    {
        var repository = new FakeEmployeeRepository();
        repository.Add(new Employee(0, new EmployeeProfile { FirstName = "Admin", LastName = "User", Email = "admin@example.test", JobTitle = "Admin" }, "admin", "opaque", UserRole.Administrator));
        var service = new EmployeeManagementService(repository);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeactivateAsync(0, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(0, new UpdateEmployeeRequest
        {
            FirstName = "Admin", LastName = "User", Email = "admin@example.test", JobTitle = "Admin", Username = "admin", IsEnabled = false
        }, CancellationToken.None));
    }

    [Fact]
    public async Task ReferencedEmployeeCannotBeDeactivated()
    {
        var repository = new FakeEmployeeRepository { HasReferences = true };
        await repository.CreateAsync(Employee(1, "employee", "employee@example.test"), CancellationToken.None);
        var service = new EmployeeManagementService(repository);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeactivateAsync(1, CancellationToken.None));
    }

    private static CreateEmployeeRequest Request(string username, string email) => new()
    {
        FirstName = "New", LastName = "Employee", Email = email, JobTitle = "Developer", Username = username, IsEnabled = true
    };
    private static Employee Employee(int id, string username, string email, bool enabled = true) => new(id, new EmployeeProfile { FirstName = "First", LastName = "Last", Email = email, JobTitle = "Developer" }, username, "opaque", UserRole.Employee, enabled);

    private sealed class FakeEmployeeRepository : IEmployeeRepository
    {
        private readonly Dictionary<int, Employee> _employees = [];
        public Employee? Created { get; private set; }
        public bool HasReferences { get; init; }
        public void Add(Employee employee) => _employees.Add(employee.EmployeeId, employee);
        public Task<Employee?> GetByIdAsync(int employeeId, CancellationToken cancellationToken) => Task.FromResult(_employees.GetValueOrDefault(employeeId));
        public Task<Employee?> GetByUsernameAsync(string username, CancellationToken cancellationToken) => Task.FromResult(_employees.Values.SingleOrDefault(x => x.Username == username));
        public Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken) => Task.FromResult(_employees.Values.SingleOrDefault(x => x.Profile.Email == email));
        public Task<IReadOnlyList<Employee>> GetPageAsync(string? search, bool includeInactive, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Employee>>(_employees.Values
            .Where(x => includeInactive || x.IsEnabled)
            .Where(x => string.IsNullOrWhiteSpace(search) || x.Username.Contains(search, StringComparison.OrdinalIgnoreCase) || x.Profile.FirstName.Contains(search, StringComparison.OrdinalIgnoreCase) || x.Profile.LastName.Contains(search, StringComparison.OrdinalIgnoreCase) || $"{x.Profile.FirstName} {x.Profile.LastName}".Contains(search, StringComparison.OrdinalIgnoreCase) || x.Profile.Email.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task<IReadOnlyList<Employee>> GetActiveAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Employee>>(_employees.Values.Where(x => x.IsEnabled).ToArray());
        public Task<bool> ExistsAsync(int employeeId, CancellationToken cancellationToken) => Task.FromResult(_employees.ContainsKey(employeeId));
        public Task<bool> IsEnabledAsync(int employeeId, CancellationToken cancellationToken) => Task.FromResult(_employees.TryGetValue(employeeId, out var e) && e.IsEnabled);
        public Task<int> CountAdministratorAccountsAsync(CancellationToken cancellationToken) => Task.FromResult(0);
        public Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken) { var id = _employees.Count == 0 ? 1 : _employees.Keys.Max() + 1; var stored = new Employee(id, employee.Profile, employee.Username, employee.PasswordHash, employee.Role, employee.IsEnabled); _employees[id] = stored; Created = stored; return Task.FromResult(id); }
        public Task<bool> UpdateManagementDataAsync(int employeeId, EmployeeProfile profile, string username, bool isEnabled, CancellationToken cancellationToken) { if (!_employees.TryGetValue(employeeId, out var employee)) return Task.FromResult(false); employee.UpdateProfile(profile); employee.ChangeUsername(username); employee.SetEnabled(isEnabled); return Task.FromResult(true); }
        public Task UpdateProfileAsync(int employeeId, EmployeeProfile profile, CancellationToken cancellationToken) { _employees[employeeId].UpdateProfile(profile); return Task.CompletedTask; }
        public Task UpdateUsernameAsync(int employeeId, string username, CancellationToken cancellationToken) { _employees[employeeId].ChangeUsername(username); return Task.CompletedTask; }
        public Task SetEnabledAsync(int employeeId, bool isEnabled, CancellationToken cancellationToken) { _employees[employeeId].SetEnabled(isEnabled); return Task.CompletedTask; }
        public Task<bool> HasProjectOrTaskReferencesAsync(int employeeId, CancellationToken cancellationToken) => Task.FromResult(HasReferences);
        public Task UpdatePasswordHashAsync(int employeeId, string passwordHash, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
