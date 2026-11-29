namespace ProjectManagement.Domain.Entities;

/// <summary>Authoritative Project aggregate persisted by the central API.</summary>
public sealed record Project(
    int ProjectId,
    string ProjectName,
    int Priority,
    int Status,
    DateOnly? BeginDate,
    DateOnly? EndDate,
    decimal? BudgetInDays,
    decimal? Budget,
    string? Notes,
    int EmployeeId,
    int? CategoryId,
    decimal PercentageOfCompletion,
    string? Location,
    string? CurrencyCode,
    bool IsArchived,
    DateTimeOffset? ArchivedAt,
    int? ArchivedByEmployeeId,
    long RecordVersion);
