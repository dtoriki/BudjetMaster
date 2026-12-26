using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Janus.Budget.Data.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261226192055_OperationMcc : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations");

        migrationBuilder.AddColumn<string>(
            name: "mcc",
            schema: "budget",
            table: "operations",
            type: "character varying(4)",
            maxLength: 4,
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations",
            sql: "(kind = 'Transfer' and target_account_id is not null and target_account_id <> account_id and category_id is null and mcc is null) or (kind <> 'Transfer' and target_account_id is null)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations");

        migrationBuilder.DropColumn(
            name: "mcc",
            schema: "budget",
            table: "operations");

        migrationBuilder.AddCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations",
            sql: "(kind = 'Transfer' and target_account_id is not null and target_account_id <> account_id and category_id is null) or (kind <> 'Transfer' and target_account_id is null)");
    }
}
