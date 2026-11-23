namespace ProjectManagement.Domain.Entities;

/// <summary>Administrator-managed Project category.</summary>
public sealed record ProjectCategory(int CategoryId, string CategoryName, bool IsActive);

/// <summary>Shared Project/Task status with a stable ID and calculated completion mapping.</summary>
public sealed record ProjectTaskStatus(int StatusId, string StatusName, decimal CompletionPercentage, bool IsActive);

/// <summary>Valid ISO 4217 project currency made available by an administrator.</summary>
public sealed record Currency(string CurrencyCode, string CurrencyName, bool IsActive);
