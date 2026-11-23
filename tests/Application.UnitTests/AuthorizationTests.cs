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
    public void AdministratorCanManageProfilesProjectsAndTasks()
    {
        Assert.True(AuthorizationService.CanUpdateEmployeeProfile(UserRole.Administrator, 0, 7));
        Assert.True(AuthorizationService.CanAccessProjectsOrTasks(UserRole.Administrator));
        Assert.True(AuthorizationService.CanManageProjects(UserRole.Administrator));
        Assert.True(AuthorizationService.CanManageTasks(UserRole.Administrator));
    }

    [Fact]
    public void EmployeeCanOnlyUpdateStatusForAssignedTask()
    {
        Assert.True(AuthorizationService.CanUpdateAssignedTaskStatus(UserRole.Employee, 7, 7));
        Assert.False(AuthorizationService.CanUpdateAssignedTaskStatus(UserRole.Employee, 7, 8));
        Assert.True(AuthorizationService.CanUpdateAssignedTaskStatus(UserRole.Administrator, 0, 8));
    }
}
