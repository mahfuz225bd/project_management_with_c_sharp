using Microsoft.AspNetCore.Http.HttpResults;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Server.Services;

namespace ProjectManagement.Server.Endpoints;

/// <summary>Administrator-maintained shared configuration endpoints.</summary>
public static class ProjectConfigurationEndpoints
{
    public static void MapProjectConfigurationEndpoints(this WebApplication app)
    {
        var categories = app.MapGroup("/api/project-categories").WithTags("Project categories");
        categories.MapGet("/", async Task<Ok<IReadOnlyList<ProjectCategoryResponse>>> (ProjectConfigurationService service, CancellationToken cancellationToken, bool includeInactive = false) =>
            TypedResults.Ok(await service.GetCategoriesAsync(includeInactive, cancellationToken)))
            .WithName("GetProjectCategories").WithSummary("List Project categories").Produces<IReadOnlyList<ProjectCategoryResponse>>();
        categories.MapPost("/", async Task<Created<ProjectCategoryResponse>> (UpsertProjectCategoryRequest request, HttpContext context, ProjectConfigurationService service, CancellationToken cancellationToken) =>
        {
            var category = await service.CreateCategoryAsync(RequestActorAccessor.Get(), request, cancellationToken);
            return TypedResults.Created($"/api/project-categories/{category.CategoryId}", category);
        }).WithName("CreateProjectCategory").WithSummary("Create a Project category").Produces<ProjectCategoryResponse>(StatusCodes.Status201Created);
        categories.MapPut("/{categoryId:int}", async Task<Ok<ProjectCategoryResponse>> (int categoryId, UpsertProjectCategoryRequest request, HttpContext context, ProjectConfigurationService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.UpdateCategoryAsync(RequestActorAccessor.Get(), categoryId, request, cancellationToken)))
            .WithName("UpdateProjectCategory").WithSummary("Rename or activate/deactivate a Project category").Produces<ProjectCategoryResponse>();

        var statuses = app.MapGroup("/api/project-task-statuses").WithTags("Project and Task statuses");
        statuses.MapGet("/", async Task<Ok<IReadOnlyList<ProjectTaskStatusResponse>>> (ProjectConfigurationService service, CancellationToken cancellationToken, bool includeInactive = false) =>
            TypedResults.Ok(await service.GetStatusesAsync(includeInactive, cancellationToken)))
            .WithName("GetProjectTaskStatuses").WithSummary("List shared Project and Task statuses").Produces<IReadOnlyList<ProjectTaskStatusResponse>>();
        statuses.MapPost("/", async Task<Created<ProjectTaskStatusResponse>> (UpsertProjectTaskStatusRequest request, HttpContext context, ProjectConfigurationService service, CancellationToken cancellationToken) =>
        {
            var status = await service.CreateStatusAsync(RequestActorAccessor.Get(), request, cancellationToken);
            return TypedResults.Created($"/api/project-task-statuses/{status.StatusId}", status);
        }).WithName("CreateProjectTaskStatus").WithSummary("Create a shared Project/Task status").Produces<ProjectTaskStatusResponse>(StatusCodes.Status201Created);
        statuses.MapPut("/{statusId:int}", async Task<Ok<ProjectTaskStatusResponse>> (int statusId, UpsertProjectTaskStatusRequest request, HttpContext context, ProjectConfigurationService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.UpdateStatusAsync(RequestActorAccessor.Get(), statusId, request, cancellationToken)))
            .WithName("UpdateProjectTaskStatus").WithSummary("Update a status mapping and recalculate affected progress").Produces<ProjectTaskStatusResponse>();

        var currencies = app.MapGroup("/api/currencies").WithTags("Currencies");
        currencies.MapGet("/", async Task<Ok<IReadOnlyList<CurrencyResponse>>> (ProjectConfigurationService service, CancellationToken cancellationToken, bool includeInactive = false) =>
            TypedResults.Ok(await service.GetCurrenciesAsync(includeInactive, cancellationToken)))
            .WithName("GetCurrencies").WithSummary("List allowed ISO 4217 currencies").Produces<IReadOnlyList<CurrencyResponse>>();
        currencies.MapPut("/{currencyCode}", async Task<Ok<CurrencyResponse>> (string currencyCode, UpsertCurrencyRequest request, HttpContext context, ProjectConfigurationService service, CancellationToken cancellationToken) =>
        {
            if (!string.Equals(currencyCode, request.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                throw new ProjectManagement.Domain.DomainValidationException("The route and payload currency codes must match.");
            return TypedResults.Ok(await service.UpsertCurrencyAsync(RequestActorAccessor.Get(), request, cancellationToken));
        }).WithName("UpsertCurrency").WithSummary("Create or update an allowed currency").Produces<CurrencyResponse>();

        var priorities = app.MapGroup("/api/project-priorities").WithTags("Project priorities");
        priorities.MapGet("/", async Task<Ok<IReadOnlyList<ProjectPriorityResponse>>> (ProjectConfigurationService service, CancellationToken cancellationToken, bool includeInactive = false) =>
            TypedResults.Ok(await service.GetPrioritiesAsync(includeInactive, cancellationToken)))
            .WithName("GetProjectPriorities").WithSummary("List the stable Low/Medium/High priority configuration").Produces<IReadOnlyList<ProjectPriorityResponse>>();
        priorities.MapPut("/{priorityId:int}", async Task<Ok<ProjectPriorityResponse>> (int priorityId, UpdateProjectPriorityRequest request, HttpContext context, ProjectConfigurationService service, CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.UpdatePriorityAsync(RequestActorAccessor.Get(), priorityId, request, cancellationToken)))
            .WithName("UpdateProjectPriority").WithSummary("Rename or deactivate a stable priority value").Produces<ProjectPriorityResponse>();
    }
}
