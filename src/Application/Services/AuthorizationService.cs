using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Services;

/// <summary>Centralized authorization decisions used by API use cases and tests.</summary>
public sealed class AuthorizationService
{
    public static bool CanReadEmployeeProfile(UserRole actorRole, int actorEmployeeId, int targetEmployeeId) =>
        actorRole == UserRole.Administrator || actorEmployeeId == targetEmployeeId;

    public static bool CanUpdateEmployeeProfile(UserRole actorRole, int actorEmployeeId, int targetEmployeeId) =>
        actorRole == UserRole.Administrator || actorEmployeeId == targetEmployeeId;

    public static bool CanManageAccounts(UserRole actorRole) => actorRole == UserRole.Administrator;

    public static bool CanAccessProjectsOrTasks(UserRole actorRole) => actorRole is UserRole.Administrator or UserRole.Employee;

    public static bool CanManageProjects(UserRole actorRole) => actorRole == UserRole.Administrator;

    public static bool CanManageTasks(UserRole actorRole) => actorRole == UserRole.Administrator;

    public static bool CanUpdateAssignedTaskStatus(UserRole actorRole, int actorEmployeeId, int assignedEmployeeId) =>
        actorRole == UserRole.Administrator || actorEmployeeId == assignedEmployeeId;
}
