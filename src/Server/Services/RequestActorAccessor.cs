using ProjectManagement.Application.Services;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Server.Services;

/// <summary>Supplies the temporary anonymous API actor while the login feature is removed.</summary>
public static class RequestActorAccessor
{
    public const int AnonymousActorEmployeeId = 0;

    public static RequestActor Get() => new(AnonymousActorEmployeeId, UserRole.Administrator);
}
