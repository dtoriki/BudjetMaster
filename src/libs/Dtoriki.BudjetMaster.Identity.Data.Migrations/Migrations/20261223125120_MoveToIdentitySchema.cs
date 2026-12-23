using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dtoriki.BudjetMaster.Identity.Data.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261223125120_MoveToIdentitySchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "identity");

        migrationBuilder.RenameTable(
            name: "openiddict_tokens",
            newName: "openiddict_tokens",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "openiddict_scopes",
            newName: "openiddict_scopes",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "openiddict_authorizations",
            newName: "openiddict_authorizations",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "openiddict_applications",
            newName: "openiddict_applications",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "identity_users",
            newName: "identity_users",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "identity_user_tokens",
            newName: "identity_user_tokens",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "identity_user_roles",
            newName: "identity_user_roles",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "identity_user_logins",
            newName: "identity_user_logins",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "identity_user_claims",
            newName: "identity_user_claims",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "identity_roles",
            newName: "identity_roles",
            newSchema: "identity");

        migrationBuilder.RenameTable(
            name: "identity_role_claims",
            newName: "identity_role_claims",
            newSchema: "identity");

        migrationBuilder.CreateIndex(
            name: "IX_identity_users_created_at_utc_id",
            schema: "identity",
            table: "identity_users",
            columns: new[] { "created_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_users_id_created_at_utc",
            schema: "identity",
            table: "identity_users",
            columns: new[] { "id", "created_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_users_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_users",
            columns: new[] { "id", "last_updated_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_users_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_users",
            columns: new[] { "last_updated_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_user_claims_created_at_utc_id",
            schema: "identity",
            table: "identity_user_claims",
            columns: new[] { "created_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_user_claims_id_created_at_utc",
            schema: "identity",
            table: "identity_user_claims",
            columns: new[] { "id", "created_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_user_claims_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_user_claims",
            columns: new[] { "id", "last_updated_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_user_claims_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_user_claims",
            columns: new[] { "last_updated_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_roles_created_at_utc_id",
            schema: "identity",
            table: "identity_roles",
            columns: new[] { "created_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_roles_id_created_at_utc",
            schema: "identity",
            table: "identity_roles",
            columns: new[] { "id", "created_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_roles_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_roles",
            columns: new[] { "id", "last_updated_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_roles_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_roles",
            columns: new[] { "last_updated_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_role_claims_created_at_utc_id",
            schema: "identity",
            table: "identity_role_claims",
            columns: new[] { "created_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_role_claims_id_created_at_utc",
            schema: "identity",
            table: "identity_role_claims",
            columns: new[] { "id", "created_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_role_claims_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_role_claims",
            columns: new[] { "id", "last_updated_at_utc" },
            unique: true,
            filter: "not(is_deleted)");

        migrationBuilder.CreateIndex(
            name: "IX_identity_role_claims_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_role_claims",
            columns: new[] { "last_updated_at_utc", "id" },
            unique: true,
            filter: "not(is_deleted)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_identity_users_created_at_utc_id",
            schema: "identity",
            table: "identity_users");

        migrationBuilder.DropIndex(
            name: "IX_identity_users_id_created_at_utc",
            schema: "identity",
            table: "identity_users");

        migrationBuilder.DropIndex(
            name: "IX_identity_users_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_users");

        migrationBuilder.DropIndex(
            name: "IX_identity_users_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_users");

        migrationBuilder.DropIndex(
            name: "IX_identity_user_claims_created_at_utc_id",
            schema: "identity",
            table: "identity_user_claims");

        migrationBuilder.DropIndex(
            name: "IX_identity_user_claims_id_created_at_utc",
            schema: "identity",
            table: "identity_user_claims");

        migrationBuilder.DropIndex(
            name: "IX_identity_user_claims_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_user_claims");

        migrationBuilder.DropIndex(
            name: "IX_identity_user_claims_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_user_claims");

        migrationBuilder.DropIndex(
            name: "IX_identity_roles_created_at_utc_id",
            schema: "identity",
            table: "identity_roles");

        migrationBuilder.DropIndex(
            name: "IX_identity_roles_id_created_at_utc",
            schema: "identity",
            table: "identity_roles");

        migrationBuilder.DropIndex(
            name: "IX_identity_roles_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_roles");

        migrationBuilder.DropIndex(
            name: "IX_identity_roles_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_roles");

        migrationBuilder.DropIndex(
            name: "IX_identity_role_claims_created_at_utc_id",
            schema: "identity",
            table: "identity_role_claims");

        migrationBuilder.DropIndex(
            name: "IX_identity_role_claims_id_created_at_utc",
            schema: "identity",
            table: "identity_role_claims");

        migrationBuilder.DropIndex(
            name: "IX_identity_role_claims_id_last_updated_at_utc",
            schema: "identity",
            table: "identity_role_claims");

        migrationBuilder.DropIndex(
            name: "IX_identity_role_claims_last_updated_at_utc_id",
            schema: "identity",
            table: "identity_role_claims");

        migrationBuilder.RenameTable(
            name: "openiddict_tokens",
            schema: "identity",
            newName: "openiddict_tokens",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "openiddict_scopes",
            schema: "identity",
            newName: "openiddict_scopes",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "openiddict_authorizations",
            schema: "identity",
            newName: "openiddict_authorizations",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "openiddict_applications",
            schema: "identity",
            newName: "openiddict_applications",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "identity_users",
            schema: "identity",
            newName: "identity_users",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "identity_user_tokens",
            schema: "identity",
            newName: "identity_user_tokens",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "identity_user_roles",
            schema: "identity",
            newName: "identity_user_roles",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "identity_user_logins",
            schema: "identity",
            newName: "identity_user_logins",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "identity_user_claims",
            schema: "identity",
            newName: "identity_user_claims",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "identity_roles",
            schema: "identity",
            newName: "identity_roles",
            newSchema: "public");

        migrationBuilder.RenameTable(
            name: "identity_role_claims",
            schema: "identity",
            newName: "identity_role_claims",
            newSchema: "public");
    }
}
