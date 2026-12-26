using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Janus.Budget.Data.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261226103714_Init : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "budget");

        migrationBuilder.CreateTable(
            name: "accounts",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                opening_balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_accounts", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "operations",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                date = table.Column<DateOnly>(type: "date", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                target_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                title = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_operations", x => x.id);
                table.CheckConstraint("CK_operations_amount", "amount > 0");
                table.CheckConstraint("CK_operations_kind", "(kind = 'Transfer' and target_account_id is not null and target_account_id <> account_id and category is null) or (kind <> 'Transfer' and target_account_id is null and category is not null)");
                table.ForeignKey(
                    name: "FK_operations_accounts_account_id",
                    column: x => x.account_id,
                    principalSchema: "budget",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_operations_accounts_target_account_id",
                    column: x => x.target_account_id,
                    principalSchema: "budget",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_accounts_user_id",
            schema: "budget",
            table: "accounts",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "IX_operations_account_id",
            schema: "budget",
            table: "operations",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_operations_target_account_id",
            schema: "budget",
            table: "operations",
            column: "target_account_id");

        migrationBuilder.CreateIndex(
            name: "IX_operations_user_id_date",
            schema: "budget",
            table: "operations",
            columns: new[] { "user_id", "date" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "operations",
            schema: "budget");

        migrationBuilder.DropTable(
            name: "accounts",
            schema: "budget");
    }
}
