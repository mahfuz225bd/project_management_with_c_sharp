namespace ProjectManagement.Domain.Entities;

/// <summary>Authoritative task aggregate. EmployeeId is the creator; AssignedTo is the responsible employee.</summary>
public sealed record TaskItem(
    int TaskId,
    int ProjectId,
    string Title,
    int Priority,
    int Status,
    decimal? Cost,
    decimal? CostInDays,
    decimal PercentageOfCompletion,
    int AssignedTo,
    string? Description,
    DateOnly? StartDate,
    DateOnly? DueDate,
    int EmployeeId,
    bool IsArchived,
    DateTimeOffset? ArchivedAt,
    int? ArchivedByEmployeeId,
    long RecordVersion);
