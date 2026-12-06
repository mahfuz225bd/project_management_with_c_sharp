using Dapper;
using MySqlConnector;
using ProjectManagement.Application;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.ValueObjects;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Dapper repository that preserves the exact baseline employee column names.</summary>
public sealed class MySqlEmployeeRepository(MySqlConnectionFactory connectionFactory) : IEmployeeRepository
{
    private const string SelectColumns = """
        SELECT employee_id AS EmployeeId,
               first_name AS FirstName,
               last_name AS LastName,
               email AS Email,
               job_title AS JobTitle,
               business_phone AS BusinessPhone,
               home_phone AS HomePhone,
               mobile_phone AS MobilePhone,
               address AS Address,
               city AS City,
               `state/province` AS StateProvince,
               `zip/postal_code` AS ZipPostalCode,
               `country/region` AS CountryRegion,
               notes AS Notes,
               username AS Username,
               password_hash AS PasswordHash,
               role AS Role,
               is_enabled AS IsEnabled
        FROM employees
        """;

    public async Task<Employee?> GetByIdAsync(int employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EmployeeRow>(
            new CommandDefinition($"{SelectColumns} WHERE employee_id = @employeeId;", new { employeeId }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    public async Task<Employee?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EmployeeRow>(
            new CommandDefinition($"{SelectColumns} WHERE username = @username;", new { username }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    public async Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EmployeeRow>(
            new CommandDefinition($"{SelectColumns} WHERE email = @email;", new { email }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<Employee>> GetActiveAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<EmployeeRow>(new CommandDefinition($"{SelectColumns} WHERE is_enabled = TRUE ORDER BY first_name, last_name;", cancellationToken: cancellationToken));
        return rows.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<Employee>> GetPageAsync(string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string sql = """
            SELECT employee_id AS EmployeeId, first_name AS FirstName, last_name AS LastName, email AS Email, job_title AS JobTitle,
                   business_phone AS BusinessPhone, home_phone AS HomePhone, mobile_phone AS MobilePhone, address AS Address, city AS City,
                   `state/province` AS StateProvince, `zip/postal_code` AS ZipPostalCode, `country/region` AS CountryRegion, notes AS Notes,
                   username AS Username, password_hash AS PasswordHash, role AS Role, is_enabled AS IsEnabled
            FROM employees
            WHERE (@includeInactive = TRUE OR is_enabled = TRUE)
              AND (@search IS NULL OR first_name LIKE @pattern OR last_name LIKE @pattern OR CONCAT(first_name, ' ', last_name) LIKE @pattern OR email LIKE @pattern OR username LIKE @pattern OR job_title LIKE @pattern)
            ORDER BY is_enabled DESC, first_name, last_name, employee_id;
            """;
        var normalized = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var rows = await connection.QueryAsync<EmployeeRow>(new CommandDefinition(sql,
            new { includeInactive, search = normalized, pattern = normalized is null ? null : $"%{normalized}%" }, cancellationToken: cancellationToken));
        return rows.Select(Map).ToArray();
    }

    public async Task<bool> ExistsAsync(int employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var result = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition("SELECT EXISTS(SELECT 1 FROM employees WHERE employee_id = @employeeId);", new { employeeId }, cancellationToken: cancellationToken));
        return result == 1;
    }

    public async Task<bool> IsEnabledAsync(int employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var result = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT EXISTS(SELECT 1 FROM employees WHERE employee_id = @employeeId AND is_enabled = TRUE);", new { employeeId }, cancellationToken: cancellationToken));
        return result == 1;
    }

    public async Task<int> CountAdministratorAccountsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition("SELECT COUNT(*) FROM employees WHERE employee_id = 0;", cancellationToken: cancellationToken));
    }

    public async Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string sql = """
            INSERT INTO employees
                (first_name, last_name, email, job_title, business_phone, home_phone, mobile_phone,
                 address, city, `state/province`, `zip/postal_code`, `country/region`, notes, username, password_hash, role, is_enabled)
            VALUES
                (@FirstName, @LastName, @Email, @JobTitle, @BusinessPhone, @HomePhone, @MobilePhone,
                 @Address, @City, @StateProvince, @ZipPostalCode, @CountryRegion, @Notes, @Username, @PasswordHash, @Role, @IsEnabled);
                SELECT LAST_INSERT_ID();
            """;
        try
        {
            return await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, Parameters(employee), cancellationToken: cancellationToken));
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            throw new DuplicateEmployeeException();
        }
    }

    public async Task<bool> UpdateManagementDataAsync(int employeeId, EmployeeProfile profile, string username, bool isEnabled, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        const string sql = """
            UPDATE employees SET
                first_name = @FirstName, last_name = @LastName, email = @Email, job_title = @JobTitle,
                business_phone = @BusinessPhone, home_phone = @HomePhone, mobile_phone = @MobilePhone,
                address = @Address, city = @City, `state/province` = @StateProvince,
                `zip/postal_code` = @ZipPostalCode, `country/region` = @CountryRegion, notes = @Notes,
                username = @Username, is_enabled = @IsEnabled
            WHERE employee_id = @EmployeeId;
            """;
        try
        {
            var affected = await connection.ExecuteAsync(new CommandDefinition(sql, new
            {
                EmployeeId = employeeId,
                profile.FirstName,
                profile.LastName,
                profile.Email,
                profile.JobTitle,
                profile.BusinessPhone,
                profile.HomePhone,
                profile.MobilePhone,
                profile.Address,
                profile.City,
                profile.StateProvince,
                profile.ZipPostalCode,
                profile.CountryRegion,
                profile.Notes,
                Username = username,
                IsEnabled = isEnabled
            }, transaction, cancellationToken: cancellationToken));
            await transaction.CommitAsync(cancellationToken);
            return affected > 0 || await ExistsAsync(employeeId, cancellationToken);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new DuplicateEmployeeException();
        }
    }

    public async Task UpdateProfileAsync(int employeeId, EmployeeProfile profile, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string sql = """
            UPDATE employees SET
                first_name = @FirstName, last_name = @LastName, email = @Email, job_title = @JobTitle,
                business_phone = @BusinessPhone, home_phone = @HomePhone, mobile_phone = @MobilePhone,
                address = @Address, city = @City, `state/province` = @StateProvince,
                `zip/postal_code` = @ZipPostalCode, `country/region` = @CountryRegion, notes = @Notes
            WHERE employee_id = @EmployeeId;
            """;
        await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            EmployeeId = employeeId,
            profile.FirstName,
            profile.LastName,
            profile.Email,
            profile.JobTitle,
            profile.BusinessPhone,
            profile.HomePhone,
            profile.MobilePhone,
            profile.Address,
            profile.City,
            profile.StateProvince,
            profile.ZipPostalCode,
            profile.CountryRegion,
            profile.Notes
        }, cancellationToken: cancellationToken));
    }

    public async Task UpdateUsernameAsync(int employeeId, string username, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE employees SET username = @username WHERE employee_id = @employeeId;",
            new { employeeId, username }, cancellationToken: cancellationToken));
    }

    public async Task SetEnabledAsync(int employeeId, bool isEnabled, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE employees SET is_enabled = @isEnabled WHERE employee_id = @employeeId;", new { employeeId, isEnabled }, cancellationToken: cancellationToken));
    }

    public async Task<bool> HasProjectOrTaskReferencesAsync(int employeeId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        const string sql = "SELECT EXISTS(SELECT 1 FROM projects WHERE employee_id = @employeeId) OR EXISTS(SELECT 1 FROM tasks WHERE employee_id = @employeeId OR assigned_to = @employeeId);";
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { employeeId }, cancellationToken: cancellationToken)) == 1;
    }

    public async Task UpdatePasswordHashAsync(int employeeId, string passwordHash, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE employees SET password_hash = @passwordHash WHERE employee_id = @employeeId;",
            new { employeeId, passwordHash }, cancellationToken: cancellationToken));
    }

    private static object Parameters(Employee employee) => new
    {
        employee.EmployeeId,
        employee.Profile.FirstName,
        employee.Profile.LastName,
        employee.Profile.Email,
        employee.Profile.JobTitle,
        employee.Profile.BusinessPhone,
        employee.Profile.HomePhone,
        employee.Profile.MobilePhone,
        employee.Profile.Address,
        employee.Profile.City,
        employee.Profile.StateProvince,
        employee.Profile.ZipPostalCode,
        employee.Profile.CountryRegion,
        employee.Profile.Notes,
        employee.Username,
        employee.PasswordHash,
        Role = employee.Role.ToString(),
        employee.IsEnabled
    };

    private static Employee Map(EmployeeRow row) => new(
        row.EmployeeId,
        new EmployeeProfile
        {
            FirstName = row.FirstName,
            LastName = row.LastName,
            Email = row.Email,
            JobTitle = row.JobTitle,
            BusinessPhone = row.BusinessPhone,
            HomePhone = row.HomePhone,
            MobilePhone = row.MobilePhone,
            Address = row.Address,
            City = row.City,
            StateProvince = row.StateProvince,
            ZipPostalCode = row.ZipPostalCode,
            CountryRegion = row.CountryRegion,
            Notes = row.Notes
        },
        row.Username,
        row.PasswordHash,
        Enum.TryParse<UserRole>(row.Role, ignoreCase: true, out var role) ? role : UserRole.Employee,
        row.IsEnabled);

    private sealed class EmployeeRow
    {
        public int EmployeeId { get; init; }
        public required string FirstName { get; init; }
        public required string LastName { get; init; }
        public required string Email { get; init; }
        public required string JobTitle { get; init; }
        public string? BusinessPhone { get; init; }
        public string? HomePhone { get; init; }
        public string? MobilePhone { get; init; }
        public string? Address { get; init; }
        public string? City { get; init; }
        public string? StateProvince { get; init; }
        public string? ZipPostalCode { get; init; }
        public string? CountryRegion { get; init; }
        public string? Notes { get; init; }
        public required string Username { get; init; }
        public required string PasswordHash { get; init; }
        public required string Role { get; init; }
        public bool IsEnabled { get; init; }
    }
}
