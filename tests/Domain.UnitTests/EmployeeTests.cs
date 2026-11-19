using ProjectManagement.Domain;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.ValueObjects;

namespace Domain.UnitTests;

public sealed class EmployeeTests
{
    [Fact]
    public void EmployeeProfileRejectsSchemaLengthViolations()
    {
        var profile = ValidProfile() with { JobTitle = new string('x', 26) };

        var action = () => new Employee(1, profile, "employee", "hash", UserRole.Employee);

        Assert.Throws<DomainValidationException>(action);
    }

    [Fact]
    public void ReservedEmployeeZeroIsAnAdministratorByConvention()
    {
        var employee = new Employee(0, ValidProfile(), "admin", "hash", UserRole.Administrator);

        Assert.Equal(Employee.ReservedAdministratorId, employee.EmployeeId);
        Assert.Equal(UserRole.Administrator, employee.Role);
    }

    [Fact]
    public void SyncOperationRequiresUuidAndPayload()
    {
        Assert.Throws<DomainValidationException>(() => new SyncOperation(Guid.Empty, "profile.update", "{}", DateTimeOffset.UtcNow));
        Assert.Throws<DomainValidationException>(() => new SyncOperation(Guid.NewGuid(), "profile.update", "", DateTimeOffset.UtcNow));
    }

    private static EmployeeProfile ValidProfile() => new()
    {
        FirstName = "Asha",
        LastName = "Rahman",
        Email = "asha@example.invalid",
        JobTitle = "Developer"
    };
}
