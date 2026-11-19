using System.Text.Json.Serialization;
using ProjectManagement.Application.Abstractions;
using ProjectManagement.Application.Services;
using ProjectManagement.Server.Endpoints;
using ProjectManagement.Server.Infrastructure;
using ProjectManagement.Server.Middleware;
using ProjectManagement.Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddServerInfrastructure(builder.Configuration);
builder.Services.AddScoped<AuthorizationService>();
builder.Services.AddScoped<ProfileService>();
builder.Services.AddScoped<BootstrapService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapHealthEndpoints();
app.MapAuthEndpoints();

app.Run();

public partial class Program;
