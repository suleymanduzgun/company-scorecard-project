using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Scorecard.Infrastructure.Persistence;

#nullable disable

namespace Scorecard.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ScorecardDbContext))]
partial class ScorecardDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.0")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

        modelBuilder.Entity("Scorecard.Domain.Audit.EventLog", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid").HasColumnName("id");
            b.Property<Guid>("ActorUserId").HasColumnType("uuid").HasColumnName("actor_user_id");
            b.Property<string>("Detail").IsRequired().HasMaxLength(1000).HasColumnType("character varying(1000)").HasColumnName("detail");
            b.Property<Guid>("EntityId").HasColumnType("uuid").HasColumnName("entity_id");
            b.Property<string>("EntityType").IsRequired().HasMaxLength(64).HasColumnType("character varying(64)").HasColumnName("entity_type");
            b.Property<string>("EventType").IsRequired().HasMaxLength(64).HasColumnType("character varying(64)").HasColumnName("event_type");
            b.Property<DateTimeOffset>("OccurredAtUtc").HasColumnType("timestamp with time zone").HasColumnName("occurred_at_utc");
            b.Property<Guid>("OrganizationId").HasColumnType("uuid").HasColumnName("org_id");
            b.HasKey("Id");
            b.HasIndex("OrganizationId", "EntityId").HasDatabaseName("ix_event_logs_org_entity");
            b.ToTable("event_logs", (string)null);
        });

        modelBuilder.Entity("Scorecard.Domain.Customers.Customer", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid").HasColumnName("id");
            b.Property<string>("ContactInfo").HasMaxLength(300).HasColumnType("character varying(300)").HasColumnName("contact_info");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("timestamp with time zone").HasColumnName("created_at_utc");
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("character varying(150)").HasColumnName("name");
            b.Property<Guid>("OrganizationId").HasColumnType("uuid").HasColumnName("org_id");
            b.Property<string[]>("Tags").IsRequired().HasColumnType("text[]").HasColumnName("tags");
            b.HasKey("Id");
            b.HasIndex("OrganizationId").HasDatabaseName("ix_customers_org_id");
            b.ToTable("customers", (string)null);
        });

        modelBuilder.Entity("Scorecard.Domain.Identity.User", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid").HasColumnName("id");
            b.Property<string>("AuthProvider").IsRequired().HasMaxLength(32).HasColumnType("character varying(32)").HasColumnName("auth_provider");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("timestamp with time zone").HasColumnName("created_at_utc");
            b.Property<string>("Email").IsRequired().HasMaxLength(254).HasColumnType("character varying(254)").HasColumnName("email");
            b.Property<string>("ExternalProviderSubject").HasMaxLength(256).HasColumnType("character varying(256)").HasColumnName("external_provider_subject");
            b.Property<int>("FailedLoginAttempts").HasColumnType("integer").HasColumnName("failed_login_attempts");
            b.Property<string>("FullName").IsRequired().HasMaxLength(120).HasColumnType("character varying(120)").HasColumnName("full_name");
            b.Property<DateTimeOffset?>("LockedUntilUtc").HasColumnType("timestamp with time zone").HasColumnName("locked_until_utc");
            b.Property<string>("NormalizedEmail").IsRequired().HasMaxLength(254).HasColumnType("character varying(254)").HasColumnName("normalized_email");
            b.Property<Guid>("OrganizationId").HasColumnType("uuid").HasColumnName("org_id");
            b.Property<string>("PasswordHash").HasMaxLength(512).HasColumnType("character varying(512)").HasColumnName("password_hash");
            b.Property<string>("Role").IsRequired().HasMaxLength(32).HasColumnType("character varying(32)").HasColumnName("role");
            b.HasKey("Id");
            b.HasIndex("NormalizedEmail").IsUnique().HasDatabaseName("ix_users_normalized_email");
            b.HasIndex("OrganizationId").HasDatabaseName("ix_users_org_id");
            b.ToTable("users", (string)null);
        });

        modelBuilder.Entity("Scorecard.Domain.Quotes.Quote", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid").HasColumnName("id");
            b.Property<DateTimeOffset?>("ClosedAtUtc").HasColumnType("timestamp with time zone").HasColumnName("closed_at_utc");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("timestamp with time zone").HasColumnName("created_at_utc");
            b.Property<Guid>("CustomerId").HasColumnType("uuid").HasColumnName("customer_id");
            b.Property<string>("LossReason").HasMaxLength(32).HasColumnType("character varying(32)").HasColumnName("loss_reason");
            b.Property<Guid>("OrganizationId").HasColumnType("uuid").HasColumnName("org_id");
            b.Property<Guid>("OwnerUserId").HasColumnType("uuid").HasColumnName("owner_user_id");
            b.Property<string>("QuoteNumber").IsRequired().HasMaxLength(32).HasColumnType("character varying(32)").HasColumnName("quote_number");
            b.Property<string>("Status").IsRequired().HasMaxLength(32).HasColumnType("character varying(32)").HasColumnName("status");
            b.Property<string>("Title").IsRequired().HasMaxLength(200).HasColumnType("character varying(200)").HasColumnName("title");
            b.Property<DateOnly?>("ValidUntil").HasColumnType("date").HasColumnName("valid_until");
            b.Property<Guid?>("WonJobId").HasColumnType("uuid").HasColumnName("won_job_id");
            b.HasKey("Id");
            b.HasIndex("CustomerId");
            b.HasIndex("OrganizationId").HasDatabaseName("ix_quotes_org_id");
            b.HasIndex("OwnerUserId");
            b.HasIndex("OrganizationId", "QuoteNumber").IsUnique().HasDatabaseName("ix_quotes_org_id_quote_number");
            b.ToTable("quotes", (string)null);
        });

        modelBuilder.Entity("Scorecard.Domain.Quotes.QuoteRevision", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid").HasColumnName("id");
            b.Property<decimal>("Amount").HasPrecision(18, 2).HasColumnType("numeric(18,2)").HasColumnName("amount");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("timestamp with time zone").HasColumnName("created_at_utc");
            b.Property<Guid>("OrganizationId").HasColumnType("uuid").HasColumnName("org_id");
            b.Property<Guid>("QuoteId").HasColumnType("uuid").HasColumnName("quote_id");
            b.Property<int>("RevisionNumber").HasColumnType("integer").HasColumnName("revision_number");
            b.Property<string>("ScopeNote").HasMaxLength(1000).HasColumnType("character varying(1000)").HasColumnName("scope_note");
            b.HasKey("Id");
            b.HasIndex("OrganizationId").HasDatabaseName("ix_quote_revisions_org_id");
            b.HasIndex("QuoteId", "RevisionNumber").IsUnique().HasDatabaseName("ix_quote_revisions_quote_id_revision_number");
            b.ToTable("quote_revisions", (string)null);
        });

        modelBuilder.Entity("Scorecard.Domain.Tenancy.Organization", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid").HasColumnName("id");
            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("timestamp with time zone").HasColumnName("created_at_utc");
            b.Property<string>("Currency").IsRequired().HasMaxLength(3).HasColumnType("character varying(3)").HasColumnName("currency");
            b.Property<int>("FiscalYearStartMonth").HasColumnType("integer").HasColumnName("fiscal_year_start_month");
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("character varying(150)").HasColumnName("name");
            b.HasKey("Id");
            b.ToTable("organizations", (string)null);
        });

        modelBuilder.Entity("Scorecard.Domain.Audit.EventLog", b =>
        {
            b.HasOne("Scorecard.Domain.Tenancy.Organization", null)
                .WithMany()
                .HasForeignKey("OrganizationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        modelBuilder.Entity("Scorecard.Domain.Customers.Customer", b =>
        {
            b.HasOne("Scorecard.Domain.Tenancy.Organization", null)
                .WithMany()
                .HasForeignKey("OrganizationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        modelBuilder.Entity("Scorecard.Domain.Identity.User", b =>
        {
            b.HasOne("Scorecard.Domain.Tenancy.Organization", null)
                .WithMany()
                .HasForeignKey("OrganizationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        modelBuilder.Entity("Scorecard.Domain.Quotes.Quote", b =>
        {
            b.HasOne("Scorecard.Domain.Customers.Customer", null)
                .WithMany()
                .HasForeignKey("CustomerId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.HasOne("Scorecard.Domain.Tenancy.Organization", null)
                .WithMany()
                .HasForeignKey("OrganizationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.HasOne("Scorecard.Domain.Identity.User", null)
                .WithMany()
                .HasForeignKey("OwnerUserId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        modelBuilder.Entity("Scorecard.Domain.Quotes.QuoteRevision", b =>
        {
            b.HasOne("Scorecard.Domain.Tenancy.Organization", null)
                .WithMany()
                .HasForeignKey("OrganizationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.HasOne("Scorecard.Domain.Quotes.Quote", null)
                .WithMany("Revisions")
                .HasForeignKey("QuoteId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        modelBuilder.Entity("Scorecard.Domain.Quotes.Quote", b =>
        {
            b.Navigation("Revisions");
        });
    }
}
