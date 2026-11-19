using ProjectManagement.Application.Services;
using ProjectManagement.Domain.Entities;

namespace Application.UnitTests;

public sealed class AuthorizationTests
{
    [Fact]
    public void EmployeeCanOnlyReadOwnProfile()
    {
        Assert.True(AuthorizationService.CanReadEmployeeProfile(UserRole.Employee, 7, 7));
        Assert.False(AuthorizationService.CanReadEmployeeProfile(UserRole.Employee, 7, 8));
    }

    [Fact]
    public void AdministratorCanManageAnyProfileButProjectMatrixRemainsGated()
    {
        Assert.True(AuthorizationService.CanUpdateEmployeeProfile(UserRole.Administrator, 0, 7));
        Assert.False(AuthorizationService.CanAccessProjectsOrTasks(UserRole.Administrator));
    }
}
