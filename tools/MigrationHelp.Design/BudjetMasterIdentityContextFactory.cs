using Dtoriki.BudjetMaster.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using MigrationHelp.Common;

namespace MigrationHelp.Design;

/// <summary>
/// Design-time фабрика контекста <see cref="BudjetMasterIdentityContext"/>.
/// Используется инструментами EF Core при генерации миграций сервера авторизации.
/// </summary>
/// <remarks>
/// Строка подключения не используется для реального соединения: команда <c>dotnet ef migrations add</c>
/// строит модель без обращения к базе данных. Провайдер обязан совпадать с рабочим (Npgsql), иначе
/// частичные индексы с фильтрами и типы колонок в сгенерированной миграции окажутся некорректными.
/// </remarks>
[DbMigrationContextInfo(nameof(BudjetMasterIdentityContext), "Dtoriki.BudjetMaster.Identity.Data.Migrations")]
public sealed class BudjetMasterIdentityContextFactory : IDesignTimeDbContextFactory<BudjetMasterIdentityContext>
{
    private const string DESIGN_TIME_CONNECTION_STRING =
        "Host=localhost;Port=5432;Database=budjet_master_design;Username=postgres;Password=postgres";

    private const string MIGRATION_ASSEMBLY_NAME = "Dtoriki.BudjetMaster.Identity.Data.Migrations";

    /// <inheritdoc/>
    public BudjetMasterIdentityContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<BudjetMasterIdentityContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            DESIGN_TIME_CONNECTION_STRING,
            npgsqlOptions => npgsqlOptions
                .MigrationsAssembly(MIGRATION_ASSEMBLY_NAME)
                .MigrationsHistoryTable(HistoryRepository.DefaultTableName, BudjetMasterIdentityContext.SCHEMA_NAME));

        return new BudjetMasterIdentityContext(optionsBuilder.Options);
    }
}
