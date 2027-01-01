using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TravelManagement.Domain.Common;
using TravelManagement.Domain.Tenants;

namespace TravelManagement.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string SoftDeleteFilter = "SoftDelete";

    public DbSet<Tenant> Tenants => Set<Tenant>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveColumnType("timestamptz");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(type => typeof(Entity).IsAssignableFrom(type.ClrType))
            .ToList();

        foreach (var entityType in entityTypes)
        {
            var entity = modelBuilder.Entity(entityType.ClrType);

            entity.Property(nameof(Entity.Id)).ValueGeneratedNever();
            entity.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                entity.HasQueryFilter(SoftDeleteFilter, NotDeleted(entityType.ClrType));
            }
        }
    }

    // Builds the lambda: entity => !entity.IsDeleted
    private static LambdaExpression NotDeleted(Type entityType)
    {
        var entity = Expression.Parameter(entityType, "entity");
        var isDeleted = Expression.Property(entity, nameof(ISoftDeletable.IsDeleted));

        return Expression.Lambda(Expression.Not(isDeleted), entity);
    }
}
