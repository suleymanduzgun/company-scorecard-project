using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scorecard.Domain.Quotes;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Infrastructure.Persistence.Configurations;

public sealed class QuoteRevisionConfiguration : IEntityTypeConfiguration<QuoteRevision>
{
    public void Configure(EntityTypeBuilder<QuoteRevision> builder)
    {
        builder.ToTable("quote_revisions");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.OrganizationId).HasColumnName("org_id").IsRequired();
        builder.Property(r => r.QuoteId).HasColumnName("quote_id").IsRequired();
        builder.Property(r => r.RevisionNumber).HasColumnName("revision_number").IsRequired();
        builder.Property(r => r.Amount).HasColumnName("amount").HasPrecision(18, 2).IsRequired();
        builder.Property(r => r.ScopeNote).HasColumnName("scope_note").HasMaxLength(1000);
        builder.Property(r => r.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasIndex(r => new { r.QuoteId, r.RevisionNumber })
            .IsUnique()
            .HasDatabaseName("ix_quote_revisions_quote_id_revision_number");

        builder.HasIndex(r => r.OrganizationId).HasDatabaseName("ix_quote_revisions_org_id");

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(r => r.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
