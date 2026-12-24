using Janus.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using MigrationHelp.Common;

namespace MigrationHelp.Design;

/// <summary>
/// Design-time фабрика контекста <see cref="JanusIdentityContext"/>.
/// Используется инструментами EF Core при генерации миграций сервера авторизации.
/// </summary>
/// <remarks>
/// Строка подключения не используется для реального соединения: команда <c>dotnet ef migrations add</c>
/// строит модель без обращения к базе данных. Провайдер обязан совпадать с рабочим (Npgsql), иначе
/// частичные индексы с фильтрами и типы колонок в сгенерированной миграции окажутся некорректными.
/// </remarks>
[DbMigrationContextInfo(nameof(JanusIdentityContext), "Janus.Identity.Data.Migrations")]
public sealed class JanusIdentityContextFactory : IDesignTimeDbContextFactory<JanusIdentityContext>
{
    private const string DESIGN_TIME_CONNECTION_STRING =
        "Host=localhost;Port=5432;Database=janus_design;Username=postgres;Password=postgres";

    private const string MIGRATION_ASSEMBLY_NAME = "Janus.Identity.Data.Migrations";

    /// <inheritdoc/>
    public JanusIdentityContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<JanusIdentityContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            DESIGN_TIME_CONNECTION_STRING,
            npgsqlOptions => npgsqlOptions
                .MigrationsAssembly(MIGRATION_ASSEMBLY_NAME)
                .MigrationsHistoryTable(HistoryRepository.DefaultTableName, JanusIdentityContext.SCHEMA_NAME));

        return new JanusIdentityContext(optionsBuilder.Options);
    }
}
