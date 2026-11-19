namespace ProjectManagement.Domain.Entities;

/// <summary>Task data mapped to the existing schema; AssignedTo remains an opaque integer by design.</summary>
public sealed record TaskItem(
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
