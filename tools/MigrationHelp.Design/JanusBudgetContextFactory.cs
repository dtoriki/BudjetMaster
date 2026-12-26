using Janus.Budget.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using MigrationHelp.Common;

namespace MigrationHelp.Design;

/// <summary>
/// Design-time фабрика контекста <see cref="JanusBudgetContext"/>.
/// Используется инструментами EF Core при генерации миграций бюджета.
/// </summary>
/// <remarks>
/// Строка подключения не используется для реального соединения: команда <c>dotnet ef migrations add</c>
/// строит модель без обращения к базе данных. Провайдер обязан совпадать с рабочим (Npgsql), иначе
/// типы колонок в сгенерированной миграции окажутся некорректными.
/// </remarks>
[DbMigrationContextInfo(nameof(JanusBudgetContext), MIGRATION_ASSEMBLY_NAME)]
public sealed class JanusBudgetContextFactory : IDesignTimeDbContextFactory<JanusBudgetContext>
{
    private const string DESIGN_TIME_CONNECTION_STRING =
        "Host=localhost;Port=5432;Database=janus_design;Username=postgres;Password=postgres";

    private const string MIGRATION_ASSEMBLY_NAME = "Janus.Budget.Data.Migrations";

    /// <inheritdoc/>
    public JanusBudgetContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<JanusBudgetContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            DESIGN_TIME_CONNECTION_STRING,
            npgsqlOptions => npgsqlOptions
                .MigrationsAssembly(MIGRATION_ASSEMBLY_NAME)
                .MigrationsHistoryTable(HistoryRepository.DefaultTableName, JanusBudgetContext.SCHEMA_NAME));

        return new JanusBudgetContext(optionsBuilder.Options);
    }
}
