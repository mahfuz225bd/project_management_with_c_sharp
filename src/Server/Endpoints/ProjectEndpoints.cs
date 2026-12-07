using Microsoft.AspNetCore.Http.HttpResults;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Server.Services;

namespace ProjectManagement.Server.Endpoints;

/// <summary>Online Project management endpoint registration.</summary>
public static class ProjectEndpoints
{
    public static void MapProjectEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/projects").WithTags("Projects");

        group.MapGet("/", async Task<Ok<PagedResponse<ProjectListItemResponse>>> (HttpContext context, ProjectService service, int page, int pageSize, string? search, bool includeArchived, string? filters, string? filterLogic, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.GetPageAsync(RequestActorAccessor.Get(), page == 0 ? 1 : page, pageSize == 0 ? 25 : pageSize, search, includeArchived, cancellationToken, ListFilterParser.Parse(filters), filterLogic ?? "AND")))
            .WithName("GetProjects").WithSummary("List authorized Projects").Produces<PagedResponse<ProjectListItemResponse>>();

        group.MapGet("/{projectId:int}", async Task<Results<Ok<ProjectResponse>, NotFound>> (int projectId, HttpContext context, ProjectService service, CancellationToken cancellationToken) =>
        {
            try { return TypedResults.Ok(await service.GetAsync(RequestActorAccessor.Get(), projectId, cancellationToken)); }
            catch (KeyNotFoundException) { return TypedResults.NotFound(); }
        }).WithName("GetProject").WithSummary("Get one authorized Project").Produces<ProjectResponse>();

        group.MapPost("/", async Task<Created<ProjectResponse>> (CreateProjectRequest request, HttpContext context, ProjectService service, CancellationToken cancellationToken) =>
        {
            var project = await service.CreateAsync(RequestActorAccessor.Get(), request, cancellationToken);
            return TypedResults.Created($"/api/projects/{project.ProjectId}", project);
        }).WithName("CreateProject").WithSummary("Create a Project").Produces<ProjectResponse>(StatusCodes.Status201Created);

        group.MapPut("/{projectId:int}", async Task<Ok<ProjectResponse>> (int projectId, UpdateProjectRequest request, HttpContext context, ProjectService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.UpdateAsync(RequestActorAccessor.Get(), projectId, request, cancellationToken)))
            .WithName("UpdateProject").WithSummary("Update a Project").Produces<ProjectResponse>();

        group.MapPost("/{projectId:int}/archive", async Task<Ok<ProjectResponse>> (int projectId, long recordVersion, HttpContext context, ProjectService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.SetArchiveStateAsync(RequestActorAccessor.Get(), projectId, true, recordVersion, cancellationToken)))
            .WithName("ArchiveProject").WithSummary("Archive a Project").Produces<ProjectResponse>();

        group.MapPost("/{projectId:int}/restore", async Task<Ok<ProjectResponse>> (int projectId, long recordVersion, HttpContext context, ProjectService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.SetArchiveStateAsync(RequestActorAccessor.Get(), projectId, false, recordVersion, cancellationToken)))
            .WithName("RestoreProject").WithSummary("Restore an archived Project").Produces<ProjectResponse>();

        group.MapDelete("/{projectId:int}", async Task<NoContent> (int projectId, long recordVersion, HttpContext context, ProjectService service, CancellationToken cancellationToken) =>
        {
            await service.DeleteAsync(RequestActorAccessor.Get(), projectId, recordVersion, cancellationToken);
            return TypedResults.NoContent();
        }).WithName("DeleteProject").WithSummary("Permanently delete a Project without Tasks").Produces(StatusCodes.Status204NoContent);
    }
}
