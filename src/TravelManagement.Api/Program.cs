using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;
using TravelManagement.Application;
using TravelManagement.Infrastructure;

const string ServiceName = "Travel Management API";

var builder = WebApplication.CreateBuilder(args);

// Allowed browser origins for CORS, per environment (see appsettings*.json).
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Generates the OpenAPI document that describes every endpoint.
builder.Services.AddOpenApi();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseCors();

// API docs are for developers only: never expose them in Production.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // GET /openapi/v1.json
    app.MapScalarApiReference();   // GET /scalar
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
});

// Read once at startup: the assembly version never changes while the app runs.
var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";

// All versioned business endpoints live under /api/v1.
var api = app.MapGroup("/api/v1");

api.MapGet("/system/info", (IWebHostEnvironment environment) =>
    TypedResults.Ok(new SystemInfo(
        Name: ServiceName,
        Version: version,
        Environment: environment.EnvironmentName)))
    .WithName("GetSystemInfo")
    .WithTags("System");

app.MapGet("/", () => TypedResults.Ok(new ServiceInfo(ServiceName)))
    .ExcludeFromDescription();

app.Run();

internal sealed record ServiceInfo(string Name);
internal sealed record SystemInfo(string Name, string Version, string Environment);
/// <summary>Exposed so integration tests can host the API with WebApplicationFactory.</summary>
public partial class Program;
