using Microsoft.EntityFrameworkCore;
using Scorecard.Application.Tenancy;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Infrastructure.Persistence;

public sealed class ScorecardDbContext(
    DbContextOptions<ScorecardDbContext> options,
    ITenantContext tenantContext) : DbContext(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<User> Users => Set<User>();

    // Exposed as a property so EF Core evaluates the tenant per DbContext instance on every query.
    private Guid? CurrentOrganizationId => tenantContext.OrganizationId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ScorecardDbContext).Assembly);

        modelBuilder.Entity<Organization>()
            .HasQueryFilter(o => CurrentOrganizationId != null && o.Id == CurrentOrganizationId);

        modelBuilder.Entity<User>()
            .HasQueryFilter(u => CurrentOrganizationId != null && u.OrganizationId == CurrentOrganizationId);
    }
}
