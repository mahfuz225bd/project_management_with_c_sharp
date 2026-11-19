using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Abstractions;

/// <summary>Read boundary for projects until the owner approves the project authorization matrix.</summary>
public interface IProjectRepository
{
    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken);
    Task<Project?> GetByIdAsync(int projectId, CancellationToken cancellationToken);
}
