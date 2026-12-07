using Dapper;
using MySqlConnector;
using ProjectManagement.Application;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>MySQL implementation of shared Project and Task configuration.</summary>
public sealed class MySqlProjectConfigurationRepository(MySqlConnectionFactory connectionFactory) : IProjectConfigurationRepository
{
    public async Task<IReadOnlyList<ProjectCategory>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<ProjectCategory>(new CommandDefinition(
            $"SELECT category_id AS CategoryId, category_name AS CategoryName, is_active AS IsActive FROM project_categories {(includeInactive ? string.Empty : "WHERE is_active = TRUE")} ORDER BY category_name;", cancellationToken: cancellationToken));
        return rows.ToArray();
    }

    public async Task<ProjectCategory?> GetCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ProjectCategory>(new CommandDefinition(
            "SELECT category_id AS CategoryId, category_name AS CategoryName, is_active AS IsActive FROM project_categories WHERE category_id = @categoryId;", new { categoryId }, cancellationToken: cancellationToken));
    }

    public async Task<int> CreateCategoryAsync(string categoryName, bool isActive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        try
        {
            return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO project_categories (category_name, is_active) VALUES (@categoryName, @isActive); SELECT LAST_INSERT_ID();", new { categoryName, isActive }, cancellationToken: cancellationToken));
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            throw new DuplicateProjectCategoryException();
        }
    }

    public async Task<bool> UpdateCategoryAsync(int categoryId, string categoryName, bool isActive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var exists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM project_categories WHERE category_id = @categoryId);", new { categoryId }, cancellationToken: cancellationToken)) == 1;
        if (!exists)
            return false;

        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE project_categories SET category_name = @categoryName, is_active = @isActive WHERE category_id = @categoryId;", new { categoryId, categoryName, isActive }, cancellationToken: cancellationToken));
            return true;
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            throw new DuplicateProjectCategoryException();
        }
    }

    public async Task<IReadOnlyList<ProjectTaskStatus>> GetStatusesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<ProjectTaskStatus>(new CommandDefinition(
            $"SELECT status_id AS StatusId, status_name AS StatusName, completion_percentage AS CompletionPercentage, is_active AS IsActive FROM project_task_statuses {(includeInactive ? string.Empty : "WHERE is_active = TRUE")} ORDER BY status_id;", cancellationToken: cancellationToken));
        return rows.ToArray();
    }

    public async Task<ProjectTaskStatus?> GetStatusAsync(int statusId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ProjectTaskStatus>(new CommandDefinition(
            "SELECT status_id AS StatusId, status_name AS StatusName, completion_percentage AS CompletionPercentage, is_active AS IsActive FROM project_task_statuses WHERE status_id = @statusId;", new { statusId }, cancellationToken: cancellationToken));
    }

    public async Task<int> CreateStatusAsync(string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "INSERT INTO project_task_statuses (status_name, completion_percentage, is_active) VALUES (@statusName, @completionPercentage, @isActive); SELECT LAST_INSERT_ID();", new { statusName, completionPercentage, isActive }, cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateStatusAsync(int statusId, string statusName, decimal completionPercentage, bool isActive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE project_task_statuses SET status_name = @statusName, completion_percentage = @completionPercentage, is_active = @isActive WHERE status_id = @statusId;", new { statusId, statusName, completionPercentage, isActive }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task RecalculateForStatusCompletionAsync(int statusId, decimal completionPercentage, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        const string updateTasks = "UPDATE tasks SET percentage_of_completion = @completionPercentage, record_version = record_version + 1 WHERE status = @statusId;";
        await connection.ExecuteAsync(new CommandDefinition(updateTasks, new { statusId, completionPercentage }, transaction, cancellationToken: cancellationToken));
        const string updateProjects = """
            UPDATE projects p
            LEFT JOIN (
                SELECT project_id, COALESCE(ROUND(SUM(percentage_of_completion * cost_in_days) / NULLIF(SUM(cost_in_days), 0), 2), 0) AS completion
                FROM tasks
                WHERE is_archived = FALSE AND cost_in_days IS NOT NULL AND cost_in_days > 0
                GROUP BY project_id
            ) t ON t.project_id = p.project_id
            SET p.percentage_of_completion = COALESCE(t.completion, 0), p.record_version = p.record_version + 1;
            """;
        await connection.ExecuteAsync(new CommandDefinition(updateProjects, transaction: transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Currency>> GetCurrenciesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<Currency>(new CommandDefinition(
            $"SELECT currency_code AS CurrencyCode, currency_name AS CurrencyName, is_active AS IsActive FROM currencies {(includeInactive ? string.Empty : "WHERE is_active = TRUE")} ORDER BY currency_code;", cancellationToken: cancellationToken));
        return rows.ToArray();
    }

    public async Task<Currency?> GetCurrencyAsync(string currencyCode, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<Currency>(new CommandDefinition(
            "SELECT currency_code AS CurrencyCode, currency_name AS CurrencyName, is_active AS IsActive FROM currencies WHERE currency_code = @currencyCode;", new { currencyCode }, cancellationToken: cancellationToken));
    }

    public async Task<bool> UpsertCurrencyAsync(Currency currency, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string sql = """
            INSERT INTO currencies (currency_code, currency_name, is_active) VALUES (@CurrencyCode, @CurrencyName, @IsActive)
            ON DUPLICATE KEY UPDATE currency_name = VALUES(currency_name), is_active = VALUES(is_active);
            """;
        return await connection.ExecuteAsync(new CommandDefinition(sql, currency, cancellationToken: cancellationToken)) > 0;
    }

    public async Task<IReadOnlyList<ProjectPriority>> GetPrioritiesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        // MariaDB TINYINT UNSIGNED is exposed by MySqlConnector as Byte. Dapper cannot
        // bind that directly to the immutable domain record's Int32 constructor.
        var rows = await connection.QueryAsync<PriorityRow>(new CommandDefinition(
            $"SELECT priority_id AS PriorityId, priority_name AS PriorityName, is_active AS IsActive FROM project_task_priorities {(includeInactive ? string.Empty : "WHERE is_active = TRUE")} ORDER BY priority_id;", cancellationToken: cancellationToken));
        return rows.Select(row => new ProjectPriority(row.PriorityId, row.PriorityName, row.IsActive)).ToArray();
    }

    public async Task<bool> UpdatePriorityAsync(int priorityId, string priorityName, bool isActive, CancellationToken cancellationToken)
    {
        if (priorityId is < 1 or > 3)
            return false;
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var exists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM project_task_priorities WHERE priority_id = @priorityId);", new { priorityId }, cancellationToken: cancellationToken)) == 1;
        if (!exists)
            return false;
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE project_task_priorities SET priority_name = @priorityName, is_active = @isActive WHERE priority_id = @priorityId;", new { priorityId, priorityName, isActive }, cancellationToken: cancellationToken));
        return true;
    }

    private sealed class PriorityRow
    {
        public int PriorityId { get; init; }
        public required string PriorityName { get; init; }
        public bool IsActive { get; init; }
    }
}
