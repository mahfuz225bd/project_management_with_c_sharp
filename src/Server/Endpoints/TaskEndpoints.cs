using Microsoft.AspNetCore.Http.HttpResults;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Server.Services;

namespace ProjectManagement.Server.Endpoints;

/// <summary>Online Task management endpoint registration.</summary>
public static class TaskEndpoints
{
    public static void MapTaskEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tasks").WithTags("Tasks");

        group.MapGet("/", async Task<Ok<PagedResponse<TaskListItemResponse>>> (HttpContext context, TaskService service, int page, int pageSize, string? search, int? projectId, bool includeArchived, string? filters, string? filterLogic, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.GetPageAsync(RequestActorAccessor.Get(), page == 0 ? 1 : page, pageSize == 0 ? 25 : pageSize, search, projectId, includeArchived, cancellationToken, ListFilterParser.Parse(filters), filterLogic ?? "AND")))
            .WithName("GetTasks").WithSummary("List authorized Tasks").Produces<PagedResponse<TaskListItemResponse>>();

        group.MapGet("/project/{projectId:int}", async Task<Ok<IReadOnlyList<TaskListItemResponse>>> (int projectId, bool includeArchived, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.GetForProjectAsync(RequestActorAccessor.Get(), projectId, includeArchived, cancellationToken)))
            .WithName("GetProjectTasks").WithSummary("List Tasks for an authorized Project").Produces<IReadOnlyList<TaskListItemResponse>>();

        group.MapGet("/{taskId:int}", async Task<Results<Ok<TaskResponse>, NotFound>> (int taskId, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
        {
            try { return TypedResults.Ok(await service.GetAsync(RequestActorAccessor.Get(), taskId, cancellationToken)); }
            catch (KeyNotFoundException) { return TypedResults.NotFound(); }
        }).WithName("GetTask").WithSummary("Get one authorized Task").Produces<TaskResponse>();

        group.MapPost("/", async Task<Created<TaskResponse>> (CreateTaskRequest request, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
        {
            var task = await service.CreateAsync(RequestActorAccessor.Get(), request, cancellationToken);
            return TypedResults.Created($"/api/tasks/{task.TaskId}", task);
        }).WithName("CreateTask").WithSummary("Create a Task").Produces<TaskResponse>(StatusCodes.Status201Created);

        group.MapPut("/{taskId:int}", async Task<Ok<TaskResponse>> (int taskId, UpdateTaskRequest request, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.UpdateAsync(RequestActorAccessor.Get(), taskId, request, cancellationToken)))
            .WithName("UpdateTask").WithSummary("Administrator update to a Task").Produces<TaskResponse>();

        group.MapPatch("/{taskId:int}/status", async Task<Ok<TaskResponse>> (int taskId, UpdateTaskStatusRequest request, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.UpdateStatusAsync(RequestActorAccessor.Get(), taskId, request, cancellationToken)))
            .WithName("UpdateTaskStatus").WithSummary("Update the status of an assigned Task").Produces<TaskResponse>();

        group.MapPost("/{taskId:int}/archive", async Task<Ok<TaskResponse>> (int taskId, long recordVersion, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.SetArchiveStateAsync(RequestActorAccessor.Get(), taskId, true, recordVersion, cancellationToken)))
            .WithName("ArchiveTask").WithSummary("Archive a Task").Produces<TaskResponse>();

        group.MapPost("/{taskId:int}/restore", async Task<Ok<TaskResponse>> (int taskId, long recordVersion, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.SetArchiveStateAsync(RequestActorAccessor.Get(), taskId, false, recordVersion, cancellationToken)))
            .WithName("RestoreTask").WithSummary("Restore an archived Task").Produces<TaskResponse>();

        group.MapDelete("/{taskId:int}", async Task<NoContent> (int taskId, long recordVersion, HttpContext context, TaskService service, CancellationToken cancellationToken) =>
        {
            await service.DeleteAsync(RequestActorAccessor.Get(), taskId, recordVersion, cancellationToken);
            return TypedResults.NoContent();
        }).WithName("DeleteTask").WithSummary("Permanently delete a Task").Produces(StatusCodes.Status204NoContent);
    }
}
