using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Janus.Budget.Data.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261226190357_UserCategories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations");

        migrationBuilder.AddColumn<Guid>(
            name: "category_id",
            schema: "budget",
            table: "operations",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "categories",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                last_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_categories", x => x.id);
                table.CheckConstraint("CK_categories_kind", "kind in ('Income', 'Expense')");
            });

        // Категории, которыми пользователь уже отметил операции, становятся его собственными.
        migrationBuilder.Sql(
            """
            insert into budget.categories (id, user_id, kind, name, created_at_utc, last_updated_at_utc)
            select gen_random_uuid(), used.user_id, used.kind, used.name, now(), now()
            from (
                select distinct user_id, kind,
                    case category
                        when 'groceries' then 'Продукты'
                        when 'cafes' then 'Кафе'
                        when 'transport' then 'Транспорт'
                        when 'housing' then 'Жильё'
                        when 'communication' then 'Связь и интернет'
                        when 'health' then 'Здоровье'
                        when 'clothes' then 'Одежда'
                        when 'leisure' then 'Отдых'
                        when 'gifts' then 'Подарки'
                        when 'salary' then 'Зарплата'
                        when 'side-job' then 'Подработка'
                        when 'cashback' then 'Кэшбэк'
                        else 'Остальное'
                    end as name
                from budget.operations
                where category is not null
            ) as used;

            update budget.operations as operation
            set category_id = category.id
            from budget.categories as category
            where category.user_id = operation.user_id
                and category.kind = operation.kind
                and category.name = case operation.category
                    when 'groceries' then 'Продукты'
                    when 'cafes' then 'Кафе'
                    when 'transport' then 'Транспорт'
                    when 'housing' then 'Жильё'
                    when 'communication' then 'Связь и интернет'
                    when 'health' then 'Здоровье'
                    when 'clothes' then 'Одежда'
                    when 'leisure' then 'Отдых'
                    when 'gifts' then 'Подарки'
                    when 'salary' then 'Зарплата'
                    when 'side-job' then 'Подработка'
                    when 'cashback' then 'Кэшбэк'
                    else 'Остальное'
                end;
            """);

        migrationBuilder.DropColumn(
            name: "category",
            schema: "budget",
            table: "operations");

        migrationBuilder.CreateIndex(
            name: "IX_operations_category_id",
            schema: "budget",
            table: "operations",
            column: "category_id");

        migrationBuilder.AddCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations",
            sql: "(kind = 'Transfer' and target_account_id is not null and target_account_id <> account_id and category_id is null) or (kind <> 'Transfer' and target_account_id is null)");

        migrationBuilder.CreateIndex(
            name: "IX_categories_user_id_kind_name",
            schema: "budget",
            table: "categories",
            columns: new[] { "user_id", "kind", "name" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_operations_categories_category_id",
            schema: "budget",
            table: "operations",
            column: "category_id",
            principalSchema: "budget",
            principalTable: "categories",
            principalColumn: "id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_operations_categories_category_id",
            schema: "budget",
            table: "operations");

        migrationBuilder.DropTable(
            name: "categories",
            schema: "budget");

        migrationBuilder.DropIndex(
            name: "IX_operations_category_id",
            schema: "budget",
            table: "operations");

        migrationBuilder.DropCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations");

        migrationBuilder.DropColumn(
            name: "category_id",
            schema: "budget",
            table: "operations");

        migrationBuilder.AddColumn<string>(
            name: "category",
            schema: "budget",
            table: "operations",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        // Своих названий прежняя схема не хранит, поэтому операции получают общую категорию.
        migrationBuilder.Sql(
            """
            update budget.operations
            set category = case kind when 'Income' then 'other-income' else 'other-expenses' end
            where kind <> 'Transfer';
            """);

        migrationBuilder.AddCheckConstraint(
            name: "CK_operations_kind",
            schema: "budget",
            table: "operations",
            sql: "(kind = 'Transfer' and target_account_id is not null and target_account_id <> account_id and category is null) or (kind <> 'Transfer' and target_account_id is null and category is not null)");
    }
}
