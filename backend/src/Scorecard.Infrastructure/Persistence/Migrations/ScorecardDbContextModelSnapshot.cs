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

        modelBuilder.Entity("Scorecard.Domain.Identity.User", b =>
        {
            b.HasOne("Scorecard.Domain.Tenancy.Organization", null)
                .WithMany()
                .HasForeignKey("OrganizationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
