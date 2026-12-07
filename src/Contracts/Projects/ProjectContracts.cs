using System.ComponentModel.DataAnnotations;

namespace ProjectManagement.Contracts.Projects;

/// <summary>A page of Project or Task data returned by list endpoints.</summary>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

/// <summary>Compact Project representation for Project lists.</summary>
public sealed record ProjectListItemResponse(int ProjectId, string ProjectName, string ProjectManagerName, string? CategoryName, int Priority, string PriorityName, int StatusId, string StatusName, decimal PercentageOfCompletion, string? CurrencyCode, bool IsArchived, long RecordVersion);

/// <summary>Complete Project representation returned by the API.</summary>
public sealed record ProjectResponse(int ProjectId, string ProjectName, string? Description, int ProjectManagerEmployeeId, string ProjectManagerName, int? CategoryId, string? CategoryName, DateOnly? BeginDate, DateOnly? EndDate, decimal? Budget, decimal? BudgetInDays, string? CurrencyCode, int Priority, string PriorityName, int StatusId, string StatusName, decimal PercentageOfCompletion, string? Location, bool IsArchived, DateTimeOffset? ArchivedAt, long RecordVersion);

/// <summary>Values required to create a Project.</summary>
public sealed record CreateProjectRequest
{
    [Required, MaxLength(255)] public required string ProjectName { get; init; }
    public string? Description { get; init; }
    [Range(0, int.MaxValue)] public required int ProjectManagerEmployeeId { get; init; }
    [Range(1, int.MaxValue)] public required int CategoryId { get; init; }
    public DateOnly? BeginDate { get; init; }
    public DateOnly? EndDate { get; init; }
    [Range(0, 9999999999999.99)] public decimal? Budget { get; init; }
    [Range(0, 9999999999999.99)] public decimal? BudgetInDays { get; init; }
    [Required, RegularExpression("^[A-Z]{3}$")] public required string CurrencyCode { get; init; }
    [Range(1, 3)] public required int Priority { get; init; }
    [Range(1, int.MaxValue)] public required int StatusId { get; init; }
    [MaxLength(500)] public string? Location { get; init; }
}

/// <summary>Values an Administrator may update on a Project.</summary>
public sealed record UpdateProjectRequest
{
    [Required, MaxLength(255)] public required string ProjectName { get; init; }
    public string? Description { get; init; }
    [Range(0, int.MaxValue)] public required int ProjectManagerEmployeeId { get; init; }
    [Range(1, int.MaxValue)] public required int CategoryId { get; init; }
    public DateOnly? BeginDate { get; init; }
    public DateOnly? EndDate { get; init; }
    [Range(0, 9999999999999.99)] public decimal? Budget { get; init; }
    [Range(0, 9999999999999.99)] public decimal? BudgetInDays { get; init; }
    [Required, RegularExpression("^[A-Z]{3}$")] public required string CurrencyCode { get; init; }
    [Range(1, 3)] public required int Priority { get; init; }
    [Range(1, int.MaxValue)] public required int StatusId { get; init; }
    [MaxLength(500)] public string? Location { get; init; }
    [Range(1, long.MaxValue)] public required long RecordVersion { get; init; }
}

/// <summary>Administrator-managed Project category.</summary>
public sealed record ProjectCategoryResponse(int CategoryId, string CategoryName, bool IsActive);

/// <summary>Values for creating or renaming a Project category.</summary>
public sealed record UpsertProjectCategoryRequest
{
    [Required, MaxLength(255)] public required string CategoryName { get; init; }
    public required bool IsActive { get; init; }
}

/// <summary>Shared Project/Task status configuration.</summary>
public sealed record ProjectTaskStatusResponse(int StatusId, string StatusName, decimal CompletionPercentage, bool IsActive);

/// <summary>Values for creating or updating a shared status configuration.</summary>
public sealed record UpsertProjectTaskStatusRequest
{
    [Required, MaxLength(100)] public required string StatusName { get; init; }
    [Range(0, 100)] public required decimal CompletionPercentage { get; init; }
    public required bool IsActive { get; init; }
}

/// <summary>An allowed ISO 4217 currency.</summary>
public sealed record CurrencyResponse(string CurrencyCode, string CurrencyName, bool IsActive);

/// <summary>Values for configuring an allowed currency.</summary>
public sealed record UpsertCurrencyRequest
{
    [Required, RegularExpression("^[A-Z]{3}$")] public required string CurrencyCode { get; init; }
    [Required, MaxLength(100)] public required string CurrencyName { get; init; }
    public required bool IsActive { get; init; }
}

/// <summary>Stable priority value configured by an Administrator.</summary>
public sealed record ProjectPriorityResponse(int PriorityId, string PriorityName, bool IsActive);

/// <summary>Rename or activate/deactivate one of the existing priority values.</summary>
public sealed record UpdateProjectPriorityRequest
{
    [Required, MaxLength(50)] public required string PriorityName { get; init; }
    public required bool IsActive { get; init; }
}

/// <summary>Compact Task representation for the reusable Project task grid.</summary>
public sealed record TaskListItemResponse(int TaskId, string TaskName, int AssignedEmployeeId, string AssignedEmployeeName, DateOnly? BeginDate, DateOnly? EndDate, decimal? CostInDays, decimal? Cost, string? CurrencyCode, int Priority, int StatusId, string StatusName, decimal CompletionPercentage, bool IsArchived, long RecordVersion)
{
    public string ArchiveLabel => IsArchived ? "ARCHIVED" : string.Empty;
    public string ScheduleDisplay => $"{BeginDateDisplay} - {EndDateDisplay}";
    public string SummaryDisplay => $"{AssignedEmployeeName} | {ScheduleDisplay} | {StatusName}{(IsArchived ? " | ARCHIVED" : string.Empty)}";
    public string BeginDateDisplay => BeginDate?.ToString("dd MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture) ?? "—";
    public string EndDateDisplay => EndDate?.ToString("dd MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture) ?? "—";
}

/// <summary>Complete Task representation used by the editor and details panel.</summary>
public sealed record TaskResponse(int TaskId, string TaskName, string? Description, int ProjectId, string ProjectName, int AssignedEmployeeId, string AssignedEmployeeName, DateOnly? BeginDate, DateOnly? EndDate, decimal? CostInDays, decimal? Cost, string? CurrencyCode, int Priority, int StatusId, string StatusName, decimal CompletionPercentage, int CreatedByEmployeeId, string CreatedByEmployeeName, bool IsArchived, DateTimeOffset? ArchivedAt, long RecordVersion);

/// <summary>Values required to create a Task.</summary>
public sealed record CreateTaskRequest
{
    [Required, MaxLength(255)] public required string TaskName { get; init; }
    [MaxLength(500)] public string? Description { get; init; }
    [Range(1, int.MaxValue)] public required int ProjectId { get; init; }
    [Range(0, int.MaxValue)] public required int AssignedEmployeeId { get; init; }
    public DateOnly? BeginDate { get; init; }
    public DateOnly? EndDate { get; init; }
    [Range(0, 9999999999999.99)] public decimal? CostInDays { get; init; }
    [Range(0, 9999999999999.99)] public decimal? Cost { get; init; }
    [Range(1, 3)] public required int Priority { get; init; }
    [Range(1, int.MaxValue)] public required int StatusId { get; init; }
}

/// <summary>Values an Administrator may update on a Task.</summary>
public sealed record UpdateTaskRequest
{
    [Required, MaxLength(255)] public required string TaskName { get; init; }
    [MaxLength(500)] public string? Description { get; init; }
    [Range(1, int.MaxValue)] public required int ProjectId { get; init; }
    [Range(0, int.MaxValue)] public required int AssignedEmployeeId { get; init; }
    public DateOnly? BeginDate { get; init; }
    public DateOnly? EndDate { get; init; }
    [Range(0, 9999999999999.99)] public decimal? CostInDays { get; init; }
    [Range(0, 9999999999999.99)] public decimal? Cost { get; init; }
    [Range(1, 3)] public required int Priority { get; init; }
    [Range(1, int.MaxValue)] public required int StatusId { get; init; }
    [Range(1, long.MaxValue)] public required long RecordVersion { get; init; }
}

/// <summary>An Employee's limited Task-status update.</summary>
public sealed record UpdateTaskStatusRequest
{
    [Range(1, int.MaxValue)] public required int StatusId { get; init; }
    [Range(1, long.MaxValue)] public required long RecordVersion { get; init; }
}

/// <summary>A server-generated location suggestion; manual text remains accepted.</summary>
public sealed record LocationSuggestionResponse(string FormattedLocation, string Provider);
