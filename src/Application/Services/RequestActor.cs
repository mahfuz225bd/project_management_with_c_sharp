using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Services;

/// <summary>Server-side actor attribution used by project/task application rules.</summary>
public sealed record RequestActor(int EmployeeId, UserRole Role);
