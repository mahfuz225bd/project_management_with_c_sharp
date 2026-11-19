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

    /// <summary>Returns false until the owner approves the unresolved project/task matrix.</summary>
    public static bool CanAccessProjectsOrTasks(UserRole actorRole) => false;
}
