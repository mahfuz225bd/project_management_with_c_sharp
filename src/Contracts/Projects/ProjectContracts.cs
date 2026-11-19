namespace ProjectManagement.Contracts.Projects;

/// <summary>Project representation using only meanings defined by the central schema.</summary>
public sealed record ProjectResponse(
    int ProjectId,
    string ProjectName,
    int? Priority,
    int? Status,
    DateOnly? BeginDate,
    DateOnly? EndDate,
    decimal? BudgetInDays,
    decimal? Budget,
    string? Notes,
    int? EmployeeId);

/// <summary>Task representation; AssignedTo is intentionally not treated as an employee relationship.</summary>
public sealed record TaskResponse(
    int TaskId,
    int ProjectId,
    string Title,
    int? Priority,
    int? Status,
    decimal? Cost,
    decimal? CostInDays,
    decimal? PercentageOfCompletion,
    int? AssignedTo,
    string? Description,
    DateOnly? StartDate,
    DateOnly? DueDate,
    int? EmployeeId);
