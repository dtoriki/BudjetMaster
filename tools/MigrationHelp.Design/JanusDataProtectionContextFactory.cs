using Janus.DataProtection.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using MigrationHelp.Common;

namespace MigrationHelp.Design;

/// <summary>
/// Design-time фабрика контекста <see cref="JanusDataProtectionContext"/>.
/// Используется инструментами EF Core при генерации миграций хранилища ключей защиты данных.
/// </summary>
/// <remarks>
/// Строка подключения не используется для реального соединения: команда <c>dotnet ef migrations add</c>
/// строит модель без обращения к базе данных. Провайдер обязан совпадать с рабочим (Npgsql), иначе
/// типы колонок в сгенерированной миграции окажутся некорректными.
/// </remarks>
[DbMigrationContextInfo(nameof(JanusDataProtectionContext), MIGRATION_ASSEMBLY_NAME)]
public sealed class JanusDataProtectionContextFactory : IDesignTimeDbContextFactory<JanusDataProtectionContext>
{
    private const string DESIGN_TIME_CONNECTION_STRING =
        "Host=localhost;Port=5432;Database=janus_design;Username=postgres;Password=postgres";

    private const string MIGRATION_ASSEMBLY_NAME = "Janus.DataProtection.Data.Migrations";

    /// <inheritdoc/>
    public JanusDataProtectionContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<JanusDataProtectionContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            DESIGN_TIME_CONNECTION_STRING,
            npgsqlOptions => npgsqlOptions
                .MigrationsAssembly(MIGRATION_ASSEMBLY_NAME)
                .MigrationsHistoryTable(HistoryRepository.DefaultTableName, JanusDataProtectionContext.SCHEMA_NAME));

        return new JanusDataProtectionContext(optionsBuilder.Options);
    }
}
