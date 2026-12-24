/*
 * Этот файл сгенерирован с помощью Claude Opus (5.6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс BudjetMasterIdentityContext.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Все таблицы Identity и OpenIddict размещаются в схеме identity.
 * 2. История миграций хранится в той же схеме.
 * 3. Модель контекста не расходится с последней миграцией по схеме таблиц.
 */

using Dtoriki.BudjetMaster.Identity.Data;
using Dtoriki.BudjetMaster.Identity.Data.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dtoriki.BudjetMaster.Auth.Tests;

public partial class BudjetMasterIdentityContextTests
{
    private const string EXPECTED_SCHEMA = "identity";

    /*
     * Этот тест проверяет, что каждая таблица модели, включая таблицы OpenIddict,
     * размещается в схеме identity.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Model_PlacesAllTablesInIdentitySchema()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();
        using IServiceScope scope = provider.CreateScope();
        BudjetMasterIdentityContext context = scope.ServiceProvider.GetRequiredService<BudjetMasterIdentityContext>();

        // Act
        string?[] schemas = context.Model
            .GetEntityTypes()
            .Select(entityType => entityType.GetSchema())
            .Distinct()
            .ToArray();

        // Assert
        Assert.Equal([EXPECTED_SCHEMA], schemas);
    }

    /*
     * Этот тест проверяет, что таблица истории миграций создаётся в схеме identity,
     * а не в схеме public общей базы.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void AddBudjetMasterIdentityData_PlacesMigrationsHistoryInIdentitySchema()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();
        using IServiceScope scope = provider.CreateScope();
        BudjetMasterIdentityContext context = scope.ServiceProvider.GetRequiredService<BudjetMasterIdentityContext>();

        // Act
        string script = context.GetService<IHistoryRepository>().GetCreateScript();

        // Assert
        Assert.Contains($"CREATE TABLE {EXPECTED_SCHEMA}.\"{HistoryRepository.DefaultTableName}\"", script);
    }

    /*
     * Этот тест проверяет, что последняя миграция размещает таблицы в той же схеме,
     * что и текущая модель контекста.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void LastMigration_UsesIdentitySchemaAsDefault()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();
        using IServiceScope scope = provider.CreateScope();
        BudjetMasterIdentityContext context = scope.ServiceProvider.GetRequiredService<BudjetMasterIdentityContext>();
        IMigrationsAssembly migrationsAssembly = context.GetService<IMigrationsAssembly>();
        Migration lastMigration = migrationsAssembly.CreateMigration(
            migrationsAssembly.Migrations.Last().Value,
            context.Database.ProviderName!);

        // Act
        string? schema = lastMigration.TargetModel.GetDefaultSchema();

        // Assert
        Assert.Equal(EXPECTED_SCHEMA, schema);
    }

    private static ServiceProvider CreateProvider()
    {
        // Соединение с базой не открывается: тесты обращаются только к модели и службам миграций.
        Dictionary<string, string?> settings = new()
        {
            [$"ConnectionStrings:{BudjetMasterIdentityDbConnection.SECTION_NAME}"] = "Host=localhost;Database=unused",
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddBudjetMasterIdentityData(configuration);

        return services.BuildServiceProvider();
    }
}
