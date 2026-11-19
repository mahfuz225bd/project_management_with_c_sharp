using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Authentication;

namespace ProjectManagement.Server.Endpoints;

/// <summary>Authentication and bootstrap endpoint registration.</summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapGet("/bootstrap/status", async (BootstrapService service, CancellationToken cancellationToken) =>
                TypedResults.Ok(await service.GetStatusAsync(cancellationToken)))
            .WithName("GetBootstrapStatus")
            .WithSummary("Check whether administrator bootstrap is available")
            .WithDescription("Reports availability without revealing credentials or security metadata.")
            .Produces<BootstrapStatusResponse>();

        group.MapPost("/bootstrap", async (BootstrapAdministratorRequest request, BootstrapService service, CancellationToken cancellationToken) =>
                TypedResults.Created("/api/auth/bootstrap/status", await service.CreateAsync(request, cancellationToken)))
            .WithName("BootstrapAdministrator")
            .WithSummary("Create the one-time administrator account")
            .WithDescription("Uses the reserved baseline administrator ID. MFA enrollment remains mandatory before sign-in.")
            .Produces<BootstrapStatusResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/sign-in", async (SignInRequest request, IAuthenticationService service, CancellationToken cancellationToken) =>
                TypedResults.Ok(await service.SignInAsync(request, cancellationToken)))
            .WithName("SignIn")
            .WithSummary("Verify credentials and advance the MFA sign-in flow")
            .WithDescription("The endpoint never returns password hashes or tokens before mandatory MFA is complete.")
            .Produces<SignInResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
