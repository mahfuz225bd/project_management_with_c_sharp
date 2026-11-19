namespace ProjectManagement.Server.Endpoints;

/// <summary>Health endpoint registration used by local development and the desktop connection indicator.</summary>
public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" }))
            .WithName("Health")
            .WithSummary("Check API process health")
            .WithDescription("This lightweight check does not claim that the central database is reachable.")
            .Produces(StatusCodes.Status200OK);
    }
}
