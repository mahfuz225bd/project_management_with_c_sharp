using ProjectManagement.Domain.Entities;
using ProjectManagement.Server.Services;

namespace Server.IntegrationTests;

public sealed class AnonymousApiActorTests
{
    [Fact]
    public void UnauthenticatedRequestsUseReservedAdministratorActorWhileLoginIsRemoved()
    {
        var actor = RequestActorAccessor.Get();

        Assert.Equal(0, actor.EmployeeId);
        Assert.Equal(UserRole.Administrator, actor.Role);
    }
}
