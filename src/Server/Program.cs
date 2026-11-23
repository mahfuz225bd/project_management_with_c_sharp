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

var app = builder.Build();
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
