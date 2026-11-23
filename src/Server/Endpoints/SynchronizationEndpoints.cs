using Microsoft.AspNetCore.Http.HttpResults;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Synchronization;
using ProjectManagement.Server.Services;

namespace ProjectManagement.Server.Endpoints;

/// <summary>Idempotent synchronization endpoints for approved offline operations.</summary>
public static class SynchronizationEndpoints
{
    public static void MapSynchronizationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/sync").WithTags("Synchronization");
        group.MapPost("/task-status", async Task<Ok<SyncTaskStatusResponse>> (SyncTaskStatusRequest request, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.SynchronizeStatusAsync(RequestActorAccessor.Get(), request, cancellationToken)))
            .WithName("SynchronizeTaskStatus")
            .WithSummary("Idempotently synchronize an offline Task status update")
            .WithDescription("The server revalidates employee assignment, version, status activity, and authorization before accepting the change.")
            .Produces<SyncTaskStatusResponse>();
    }
}
