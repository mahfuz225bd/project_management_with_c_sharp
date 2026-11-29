using System.Text.Json.Serialization;
using ProjectManagement.Application.Services;
using ProjectManagement.Server.Endpoints;
using ProjectManagement.Server.Infrastructure;
using ProjectManagement.Server.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddServerInfrastructure(builder.Configuration);
builder.Services.AddScoped<AuthorizationService>();
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<ProjectConfigurationService>();
builder.Services.AddScoped<EmployeeManagementService>();

var app = builder.Build();

if (app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration["MySql:ConnectionString"]))
{
    StartupDiagnostics.MissingMySqlConfiguration(app.Logger);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapHealthEndpoints();
app.MapProjectEndpoints();
app.MapTaskEndpoints();
app.MapProjectConfigurationEndpoints();
app.MapEmployeeDirectoryEndpoints();
app.MapSynchronizationEndpoints();

app.Run();

public partial class Program;

internal static partial class StartupDiagnostics
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "MySql:ConnectionString is not configured. Set it for local Development with `dotnet user-secrets set --project src/Server/Server.csproj \"MySql:ConnectionString\" \"<connection-string>\"`. Database-backed endpoints will return HTTP 503 until configured.")]
    internal static partial void MissingMySqlConfiguration(ILogger logger);
}
