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

        app.MapGet("/health/ready", async (ProjectManagement.Server.Infrastructure.MySql.MySqlConnectionFactory connectionFactory, CancellationToken cancellationToken) =>
            {
                await using var connection = await connectionFactory.OpenAsync(cancellationToken);
                return TypedResults.Ok(new { status = "ready", database = "available" });
            })
            .WithName("Readiness")
            .WithSummary("Check whether the API can connect to its central database")
            .WithDescription("Returns no database address, username, or credential information.")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }
}
