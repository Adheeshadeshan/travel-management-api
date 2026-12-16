using Microsoft.EntityFrameworkCore;

namespace TravelManagement.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
