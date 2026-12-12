using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Scorecard.Infrastructure.Persistence;

#nullable disable

namespace Scorecard.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ScorecardDbContext))]
[Migration("20261212124000_AddCustomersQuotesEventLog")]
public sealed partial class AddCustomersQuotesEventLog : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "customers",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                org_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                contact_info = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                tags = table.Column<string[]>(type: "text[]", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_customers", x => x.id);
                table.ForeignKey(
                    name: "FK_customers_organizations_org_id",
                    column: x => x.org_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "quotes",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                org_id = table.Column<Guid>(type: "uuid", nullable: false),
                quote_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                valid_until = table.Column<DateOnly>(type: "date", nullable: true),
                loss_reason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                won_job_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                closed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_quotes", x => x.id);
                table.ForeignKey(
                    name: "FK_quotes_organizations_org_id",
                    column: x => x.org_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_quotes_customers_customer_id",
                    column: x => x.customer_id,
                    principalTable: "customers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_quotes_users_owner_user_id",
                    column: x => x.owner_user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "quote_revisions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                org_id = table.Column<Guid>(type: "uuid", nullable: false),
                quote_id = table.Column<Guid>(type: "uuid", nullable: false),
                revision_number = table.Column<int>(type: "integer", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                scope_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_quote_revisions", x => x.id);
                table.ForeignKey(
                    name: "FK_quote_revisions_organizations_org_id",
                    column: x => x.org_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_quote_revisions_quotes_quote_id",
                    column: x => x.quote_id,
                    principalTable: "quotes",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "event_logs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                org_id = table.Column<Guid>(type: "uuid", nullable: false),
                entity_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                event_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                detail = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_event_logs", x => x.id);
                table.ForeignKey(
                    name: "FK_event_logs_organizations_org_id",
                    column: x => x.org_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "ix_customers_org_id", table: "customers", column: "org_id");
        migrationBuilder.CreateIndex(name: "IX_quotes_customer_id", table: "quotes", column: "customer_id");
        migrationBuilder.CreateIndex(name: "ix_quotes_org_id", table: "quotes", column: "org_id");
        migrationBuilder.CreateIndex(name: "IX_quotes_owner_user_id", table: "quotes", column: "owner_user_id");
        migrationBuilder.CreateIndex(name: "ix_quotes_org_id_quote_number", table: "quotes", columns: new[] { "org_id", "quote_number" }, unique: true);
        migrationBuilder.CreateIndex(name: "ix_quote_revisions_org_id", table: "quote_revisions", column: "org_id");
        migrationBuilder.CreateIndex(name: "ix_quote_revisions_quote_id_revision_number", table: "quote_revisions", columns: new[] { "quote_id", "revision_number" }, unique: true);
        migrationBuilder.CreateIndex(name: "ix_event_logs_org_entity", table: "event_logs", columns: new[] { "org_id", "entity_id" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "event_logs");
        migrationBuilder.DropTable(name: "quote_revisions");
        migrationBuilder.DropTable(name: "quotes");
        migrationBuilder.DropTable(name: "customers");
    }
}
