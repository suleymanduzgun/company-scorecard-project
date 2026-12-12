using Microsoft.EntityFrameworkCore;
using Scorecard.Application.Tenancy;
using Scorecard.Domain.Audit;
using Scorecard.Domain.Customers;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Quotes;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Infrastructure.Persistence;

public sealed class ScorecardDbContext(
    DbContextOptions<ScorecardDbContext> options,
    ITenantContext tenantContext) : DbContext(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteRevision> QuoteRevisions => Set<QuoteRevision>();
    public DbSet<EventLog> EventLogs => Set<EventLog>();

    // Exposed as a property so EF Core evaluates the tenant per DbContext instance on every query.
    private Guid? CurrentOrganizationId => tenantContext.OrganizationId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ScorecardDbContext).Assembly);

        modelBuilder.Entity<Organization>()
            .HasQueryFilter(o => CurrentOrganizationId != null && o.Id == CurrentOrganizationId);

        modelBuilder.Entity<User>()
            .HasQueryFilter(u => CurrentOrganizationId != null && u.OrganizationId == CurrentOrganizationId);

        modelBuilder.Entity<Customer>()
            .HasQueryFilter(c => CurrentOrganizationId != null && c.OrganizationId == CurrentOrganizationId);

        modelBuilder.Entity<Quote>()
            .HasQueryFilter(q => CurrentOrganizationId != null && q.OrganizationId == CurrentOrganizationId);

        modelBuilder.Entity<QuoteRevision>()
            .HasQueryFilter(r => CurrentOrganizationId != null && r.OrganizationId == CurrentOrganizationId);

        modelBuilder.Entity<EventLog>()
            .HasQueryFilter(e => CurrentOrganizationId != null && e.OrganizationId == CurrentOrganizationId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnsureAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnsureAppendOnly()
    {
        var invalidAppendOnlyMutation = ChangeTracker.Entries()
            .Any(e =>
                (e.Entity is QuoteRevision or EventLog) &&
                e.State is EntityState.Modified or EntityState.Deleted);

        if (invalidAppendOnlyMutation)
        {
            throw new InvalidOperationException(
                "QuoteRevision ve EventLog kayıtları salt-ekleme (append-only) kuralına tabidir; değiştirilemez veya silinemez.");
        }
    }
}
