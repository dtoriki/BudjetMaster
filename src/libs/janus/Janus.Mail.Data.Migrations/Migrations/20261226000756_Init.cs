using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Janus.Mail.Data.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261226000756_Init : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "mail");

        migrationBuilder.CreateTable(
            name: "queued_letters",
            schema: "mail",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                payload = table.Column<byte[]>(type: "bytea", nullable: true),
                attempts = table.Column<int>(type: "integer", nullable: false),
                next_attempt_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_error = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_queued_letters", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_queued_letters_next_attempt_at_utc",
            schema: "mail",
            table: "queued_letters",
            column: "next_attempt_at_utc",
            filter: "status = 'Pending'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "queued_letters",
            schema: "mail");
    }
}
