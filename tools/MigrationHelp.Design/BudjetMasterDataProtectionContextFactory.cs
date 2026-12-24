using Dtoriki.BudjetMaster.DataProtection.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using MigrationHelp.Common;

namespace MigrationHelp.Design;

/// <summary>
/// Design-time фабрика контекста <see cref="BudjetMasterDataProtectionContext"/>.
/// Используется инструментами EF Core при генерации миграций хранилища ключей защиты данных.
/// </summary>
/// <remarks>
/// Строка подключения не используется для реального соединения: команда <c>dotnet ef migrations add</c>
/// строит модель без обращения к базе данных. Провайдер обязан совпадать с рабочим (Npgsql), иначе
/// типы колонок в сгенерированной миграции окажутся некорректными.
/// </remarks>
[DbMigrationContextInfo(nameof(BudjetMasterDataProtectionContext), MIGRATION_ASSEMBLY_NAME)]
public sealed class BudjetMasterDataProtectionContextFactory : IDesignTimeDbContextFactory<BudjetMasterDataProtectionContext>
{
    private const string DESIGN_TIME_CONNECTION_STRING =
        "Host=localhost;Port=5432;Database=budjet_master_design;Username=postgres;Password=postgres";

    private const string MIGRATION_ASSEMBLY_NAME = "Dtoriki.BudjetMaster.DataProtection.Data.Migrations";

    /// <inheritdoc/>
    public BudjetMasterDataProtectionContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<BudjetMasterDataProtectionContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            DESIGN_TIME_CONNECTION_STRING,
            npgsqlOptions => npgsqlOptions
                .MigrationsAssembly(MIGRATION_ASSEMBLY_NAME)
                .MigrationsHistoryTable(HistoryRepository.DefaultTableName, BudjetMasterDataProtectionContext.SCHEMA_NAME));

        return new BudjetMasterDataProtectionContext(optionsBuilder.Options);
    }
}
