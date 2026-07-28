using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dtoriki.BudjetMaster.Identity.Data.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "identity_roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    recovered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "identity_users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    recovered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "openiddict_applications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    application_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    client_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    client_secret = table.Column<string>(type: "text", nullable: true),
                    client_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    concurrency_token = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    consent_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    display_name = table.Column<string>(type: "text", nullable: true),
                    display_names = table.Column<string>(type: "text", nullable: true),
                    json_web_key_set = table.Column<string>(type: "text", nullable: true),
                    permissions = table.Column<string>(type: "text", nullable: true),
                    post_logout_redirect_uris = table.Column<string>(type: "text", nullable: true),
                    properties = table.Column<string>(type: "text", nullable: true),
                    redirect_uris = table.Column<string>(type: "text", nullable: true),
                    requirements = table.Column<string>(type: "text", nullable: true),
                    settings = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_openiddict_applications", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "openiddict_scopes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    concurrency_token = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    descriptions = table.Column<string>(type: "text", nullable: true),
                    display_name = table.Column<string>(type: "text", nullable: true),
                    display_names = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    properties = table.Column<string>(type: "text", nullable: true),
                    resources = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_openiddict_scopes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "identity_role_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    claim_value = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    recovered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_role_claims", x => x.id);
                    table.ForeignKey(
                        name: "FK_identity_role_claims_identity_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "identity_roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    claim_value = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    recovered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_user_claims", x => x.id);
                    table.ForeignKey(
                        name: "FK_identity_user_claims_identity_users_user_id",
                        column: x => x.user_id,
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_logins",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    provider_key = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    provider_display_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    recovered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_user_logins", x => x.id);
                    table.ForeignKey(
                        name: "FK_identity_user_logins_identity_users_user_id",
                        column: x => x.user_id,
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    recovered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_user_roles", x => x.id);
                    table.ForeignKey(
                        name: "FK_identity_user_roles_identity_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "identity_roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_identity_user_roles_identity_users_user_id",
                        column: x => x.user_id,
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    value = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    recovered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_user_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_identity_user_tokens_identity_users_user_id",
                        column: x => x.user_id,
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "openiddict_authorizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: true),
                    concurrency_token = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    creation_date_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    properties = table.Column<string>(type: "text", nullable: true),
                    scopes = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    subject = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_openiddict_authorizations", x => x.id);
                    table.ForeignKey(
                        name: "FK_openiddict_authorizations_openiddict_applications_applicati~",
                        column: x => x.application_id,
                        principalTable: "openiddict_applications",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "openiddict_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: true),
                    authorization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    concurrency_token = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    creation_date_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    expiration_date_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    payload = table.Column<string>(type: "text", nullable: true),
                    properties = table.Column<string>(type: "text", nullable: true),
                    redemption_date_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reference_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    subject = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_openiddict_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_openiddict_tokens_openiddict_applications_application_id",
                        column: x => x.application_id,
                        principalTable: "openiddict_applications",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_openiddict_tokens_openiddict_authorizations_authorization_id",
                        column: x => x.authorization_id,
                        principalTable: "openiddict_authorizations",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_identity_role_claims_created_at_utc",
                table: "identity_role_claims",
                column: "created_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_role_claims_last_updated_at_utc",
                table: "identity_role_claims",
                column: "last_updated_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_role_claims_role_id",
                table: "identity_role_claims",
                column: "role_id",
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_role_claims_role_id_claim_type",
                table: "identity_role_claims",
                columns: new[] { "role_id", "claim_type" },
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_roles_created_at_utc",
                table: "identity_roles",
                column: "created_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_roles_last_updated_at_utc",
                table: "identity_roles",
                column: "last_updated_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "identity_roles",
                column: "normalized_name",
                unique: true,
                filter: "not(is_deleted) and (normalized_name IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_claims_created_at_utc",
                table: "identity_user_claims",
                column: "created_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_claims_last_updated_at_utc",
                table: "identity_user_claims",
                column: "last_updated_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_claims_user_id",
                table: "identity_user_claims",
                column: "user_id",
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_claims_user_id_claim_type",
                table: "identity_user_claims",
                columns: new[] { "user_id", "claim_type" },
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_created_at_utc",
                table: "identity_user_logins",
                column: "created_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_created_at_utc_id",
                table: "identity_user_logins",
                columns: new[] { "created_at_utc", "id" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_id_created_at_utc",
                table: "identity_user_logins",
                columns: new[] { "id", "created_at_utc" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_id_last_updated_at_utc",
                table: "identity_user_logins",
                columns: new[] { "id", "last_updated_at_utc" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_last_updated_at_utc",
                table: "identity_user_logins",
                column: "last_updated_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_last_updated_at_utc_id",
                table: "identity_user_logins",
                columns: new[] { "last_updated_at_utc", "id" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_login_provider_provider_key",
                table: "identity_user_logins",
                columns: new[] { "login_provider", "provider_key" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_logins_user_id",
                table: "identity_user_logins",
                column: "user_id",
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_created_at_utc",
                table: "identity_user_roles",
                column: "created_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_created_at_utc_id",
                table: "identity_user_roles",
                columns: new[] { "created_at_utc", "id" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_id_created_at_utc",
                table: "identity_user_roles",
                columns: new[] { "id", "created_at_utc" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_id_last_updated_at_utc",
                table: "identity_user_roles",
                columns: new[] { "id", "last_updated_at_utc" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_last_updated_at_utc",
                table: "identity_user_roles",
                column: "last_updated_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_last_updated_at_utc_id",
                table: "identity_user_roles",
                columns: new[] { "last_updated_at_utc", "id" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_role_id",
                table: "identity_user_roles",
                column: "role_id",
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_user_id",
                table: "identity_user_roles",
                column: "user_id",
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_roles_user_id_role_id",
                table: "identity_user_roles",
                columns: new[] { "user_id", "role_id" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_created_at_utc",
                table: "identity_user_tokens",
                column: "created_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_created_at_utc_id",
                table: "identity_user_tokens",
                columns: new[] { "created_at_utc", "id" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_id_created_at_utc",
                table: "identity_user_tokens",
                columns: new[] { "id", "created_at_utc" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_id_last_updated_at_utc",
                table: "identity_user_tokens",
                columns: new[] { "id", "last_updated_at_utc" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_last_updated_at_utc",
                table: "identity_user_tokens",
                column: "last_updated_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_last_updated_at_utc_id",
                table: "identity_user_tokens",
                columns: new[] { "last_updated_at_utc", "id" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_user_id",
                table: "identity_user_tokens",
                column: "user_id",
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_user_tokens_user_id_login_provider_name",
                table: "identity_user_tokens",
                columns: new[] { "user_id", "login_provider", "name" },
                unique: true,
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "identity_users",
                column: "normalized_email",
                unique: true,
                filter: "not(is_deleted) and (normalized_email IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_users_created_at_utc",
                table: "identity_users",
                column: "created_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "IX_identity_users_last_updated_at_utc",
                table: "identity_users",
                column: "last_updated_at_utc",
                descending: new bool[0],
                filter: "not(is_deleted)");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "identity_users",
                column: "normalized_user_name",
                unique: true,
                filter: "not(is_deleted) and (normalized_user_name IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_applications_client_id",
                table: "openiddict_applications",
                column: "client_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_applications_created_at_utc",
                table: "openiddict_applications",
                column: "created_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_applications_last_updated_at_utc",
                table: "openiddict_applications",
                column: "last_updated_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_authorizations_application_id_status_subject_type",
                table: "openiddict_authorizations",
                columns: new[] { "application_id", "status", "subject", "type" });

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_authorizations_created_at_utc",
                table: "openiddict_authorizations",
                column: "created_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_authorizations_last_updated_at_utc",
                table: "openiddict_authorizations",
                column: "last_updated_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_scopes_created_at_utc",
                table: "openiddict_scopes",
                column: "created_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_scopes_last_updated_at_utc",
                table: "openiddict_scopes",
                column: "last_updated_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_scopes_name",
                table: "openiddict_scopes",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_tokens_application_id_status_subject_type",
                table: "openiddict_tokens",
                columns: new[] { "application_id", "status", "subject", "type" });

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_tokens_authorization_id",
                table: "openiddict_tokens",
                column: "authorization_id");

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_tokens_created_at_utc",
                table: "openiddict_tokens",
                column: "created_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_tokens_last_updated_at_utc",
                table: "openiddict_tokens",
                column: "last_updated_at_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_openiddict_tokens_reference_id",
                table: "openiddict_tokens",
                column: "reference_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "identity_role_claims");

            migrationBuilder.DropTable(
                name: "identity_user_claims");

            migrationBuilder.DropTable(
                name: "identity_user_logins");

            migrationBuilder.DropTable(
                name: "identity_user_roles");

            migrationBuilder.DropTable(
                name: "identity_user_tokens");

            migrationBuilder.DropTable(
                name: "openiddict_scopes");

            migrationBuilder.DropTable(
                name: "openiddict_tokens");

            migrationBuilder.DropTable(
                name: "identity_roles");

            migrationBuilder.DropTable(
                name: "identity_users");

            migrationBuilder.DropTable(
                name: "openiddict_authorizations");

            migrationBuilder.DropTable(
                name: "openiddict_applications");
        }
    }
}
