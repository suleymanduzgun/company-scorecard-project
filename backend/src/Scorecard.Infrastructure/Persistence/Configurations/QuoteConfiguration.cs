using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scorecard.Domain.Customers;
using Scorecard.Domain.Identity;
using Scorecard.Domain.Quotes;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Infrastructure.Persistence.Configurations;

public sealed class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        builder.ToTable("quotes");

        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).HasColumnName("id");
        builder.Property(q => q.OrganizationId).HasColumnName("org_id").IsRequired();
        builder.Property(q => q.QuoteNumber).HasColumnName("quote_number").HasMaxLength(32).IsRequired();
        builder.Property(q => q.CustomerId).HasColumnName("customer_id").IsRequired();
        builder.Property(q => q.OwnerUserId).HasColumnName("owner_user_id").IsRequired();
        builder.Property(q => q.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(q => q.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(q => q.ValidUntil).HasColumnName("valid_until");
        builder.Property(q => q.LossReason)
            .HasColumnName("loss_reason")
            .HasConversion<string>()
            .HasMaxLength(32);
        builder.Property(q => q.WonJobId).HasColumnName("won_job_id");
        builder.Property(q => q.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(q => q.ClosedAtUtc).HasColumnName("closed_at_utc");

        builder.HasIndex(q => new { q.OrganizationId, q.QuoteNumber })
            .IsUnique()
            .HasDatabaseName("ix_quotes_org_id_quote_number");

        builder.HasIndex(q => q.OrganizationId).HasDatabaseName("ix_quotes_org_id");

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(q => q.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(q => q.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(q => q.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(q => q.Revisions)
            .WithOne()
            .HasForeignKey(r => r.QuoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(q => q.Revisions)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
