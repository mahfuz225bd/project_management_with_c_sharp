using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Server.Infrastructure.MySql;

namespace ProjectManagement.Server.Infrastructure;

/// <summary>Registers server persistence adapters.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddServerInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(MySqlOptions.SectionName).Get<MySqlOptions>() ?? new MySqlOptions();
        services.AddSingleton(options);
        services.AddSingleton<MySqlConnectionFactory>();
        services.AddScoped<IEmployeeRepository, MySqlEmployeeRepository>();
        services.AddScoped<IProjectRepository, MySqlProjectRepository>();
        services.AddScoped<ITaskRepository, MySqlTaskRepository>();
        services.AddScoped<IProjectConfigurationRepository, MySqlProjectConfigurationRepository>();
        services.AddScoped<IAuditRepository, MySqlAuditRepository>();
        return services;
    }
}
