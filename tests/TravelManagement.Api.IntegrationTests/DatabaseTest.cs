using Microsoft.Extensions.DependencyInjection;
using TravelManagement.Infrastructure.Persistence;

namespace TravelManagement.Api.IntegrationTests;

/// <summary>Base class for tests that use the database. Each test starts with empty tables.</summary>
public abstract class DatabaseTest(ApiFactory factory) : IAsyncLifetime
{
    protected ApiFactory Factory { get; } = factory;

    /// <summary>Runs before every test.</summary>
    public async ValueTask InitializeAsync()
    {
        Factory.Clock.Now = TestClock.Start;
        Factory.CurrentUser.UserId = null;
        await Factory.ResetDatabaseAsync();
    }

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <summary>Runs code with its own AppDbContext, like a separate request.</summary>
    protected async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        await using var scope = Factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
