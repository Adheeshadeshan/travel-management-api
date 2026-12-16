using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using TravelManagement.Application;
using TravelManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();


app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
});

app.MapGet("/", () => TypedResults.Ok(new ServiceInfo("Travel Management API")))
    .ExcludeFromDescription();

app.Run();

internal sealed record ServiceInfo(string Name);

/// <summary>Exposed so integration tests can host the API with WebApplicationFactory.</summary>
public partial class Program;
