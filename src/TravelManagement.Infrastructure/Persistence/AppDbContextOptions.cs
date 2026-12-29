using Microsoft.EntityFrameworkCore;

namespace TravelManagement.Infrastructure.Persistence;

public static class AppDbContextOptions
{
    public static DbContextOptionsBuilder UseAppDatabase(
        this DbContextOptionsBuilder options,
        string connectionString) =>
        options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
}
