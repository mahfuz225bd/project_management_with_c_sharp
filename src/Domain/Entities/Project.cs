namespace ProjectManagement.Domain.Entities;

/// <summary>Project data mapped to the existing central schema without adding business meanings to numeric fields.</summary>
public sealed record Project(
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
