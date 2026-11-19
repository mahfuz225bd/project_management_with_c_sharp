using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Server.Infrastructure.MySql;
using ProjectManagement.Server.Infrastructure.Security;

namespace ProjectManagement.Server.Infrastructure;

/// <summary>Registers server persistence and security adapters.</summary>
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
        services.AddSingleton<IPasswordService, IdentityPasswordService>();
        return services;
    }
}
