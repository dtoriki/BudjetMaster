/*
 * Этот файл сгенерирован с помощью Claude Opus (5.6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы BudjetMasterDataProtectionContext и DependencyInjection
 * слоя хранения ключей защиты данных.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Таблица ключей и история миграций размещаются в схеме data_protection.
 * 2. Последняя миграция использует ту же схему, что и модель контекста.
 * 3. Data Protection хранит ключи в контексте, а не в профиле пользователя.
 * 4. Имя приложения задаётся явно и не может быть пустым.
 * 5. Значения ключей не попадают в журнал SQL-команд.
 */

using Dtoriki.BudjetMaster.DataProtection.Data;
using Dtoriki.BudjetMaster.DataProtection.Data.DependencyInjection;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Dtoriki.BudjetMaster.Auth.Tests;

public partial class BudjetMasterDataProtectionTests
{
    private const string APPLICATION_NAME = "Test.Application";
    private const string EXPECTED_SCHEMA = "data_protection";

    /*
     * Этот тест проверяет, что таблица ключей размещается в схеме data_protection
     * и именуется в стиле lower_snake_case.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Model_PlacesKeysTableInDataProtectionSchema()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();
        using IServiceScope scope = provider.CreateScope();
        BudjetMasterDataProtectionContext context = scope.ServiceProvider.GetRequiredService<BudjetMasterDataProtectionContext>();

        // Act
        string? table = context.Model.FindEntityType(typeof(DataProtectionKey))!.GetSchemaQualifiedTableName();

        // Assert
        Assert.Equal($"{EXPECTED_SCHEMA}.data_protection_keys", table);
    }

    /*
     * Этот тест проверяет, что таблица истории миграций создаётся в схеме data_protection
     * и не смешивается с историей других контекстов общей базы.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void AddBudjetMasterDataProtection_PlacesMigrationsHistoryInDataProtectionSchema()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();
        using IServiceScope scope = provider.CreateScope();
        BudjetMasterDataProtectionContext context = scope.ServiceProvider.GetRequiredService<BudjetMasterDataProtectionContext>();

        // Act
        string script = context.GetService<IHistoryRepository>().GetCreateScript();

        // Assert
        Assert.Contains($"CREATE TABLE {EXPECTED_SCHEMA}.\"{HistoryRepository.DefaultTableName}\"", script);
    }

    /*
     * Этот тест проверяет, что последняя миграция размещает таблицу в той же схеме,
     * что и текущая модель контекста.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void LastMigration_UsesDataProtectionSchemaAsDefault()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();
        using IServiceScope scope = provider.CreateScope();
        BudjetMasterDataProtectionContext context = scope.ServiceProvider.GetRequiredService<BudjetMasterDataProtectionContext>();
        IMigrationsAssembly migrationsAssembly = context.GetService<IMigrationsAssembly>();
        Migration lastMigration = migrationsAssembly.CreateMigration(
            migrationsAssembly.Migrations.Last().Value,
            context.Database.ProviderName!);

        // Act
        string? schema = lastMigration.TargetModel.GetDefaultSchema();

        // Assert
        Assert.Equal(EXPECTED_SCHEMA, schema);
    }

    /*
     * Этот тест проверяет, что хранилищем ключей назначен контекст базы данных,
     * а не папка в профиле пользователя, используемая по умолчанию.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void AddBudjetMasterDataProtection_StoresKeysInContext()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();

        // Act
        KeyManagementOptions options = provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;

        // Assert
        Assert.IsType<EntityFrameworkCoreXmlRepository<BudjetMasterDataProtectionContext>>(options.XmlRepository);
    }

    /*
     * Этот тест проверяет, что изоляция приложения определяется переданным именем,
     * а не путём к каталогу, из которого запущен процесс.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void AddBudjetMasterDataProtection_UsesPassedApplicationName()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();

        // Act
        string? discriminator = provider.GetRequiredService<IOptions<DataProtectionOptions>>().Value.ApplicationDiscriminator;

        // Assert
        Assert.Equal(APPLICATION_NAME, discriminator);
    }

    /*
     * Этот тест проверяет, что пустое имя приложения отклоняется при регистрации.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("")]
    [InlineData("  ")]
    public void AddBudjetMasterDataProtection_Throws_WhenApplicationNameIsBlank(string applicationName)
    {
        // Arrange
        ServiceCollection services = new();
        IConfiguration configuration = CreateConfiguration();

        // Act
        Action act = () => services.AddBudjetMasterDataProtection(configuration, applicationName);

        // Assert
        Assert.Throws<ArgumentException>(act);
    }

    /*
     * Этот тест проверяет, что вывод параметров SQL-команд отключён для контекста ключей,
     * даже если он включён в секции подключения.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void AddBudjetMasterDataProtection_DisablesSensitiveDataLogging_WhenEnabledInConfiguration()
    {
        // Arrange
        using ServiceProvider provider = CreateProvider();

        // Act
        CoreOptionsExtension options = provider
            .GetRequiredService<DbContextOptions<BudjetMasterDataProtectionContext>>()
            .GetExtension<CoreOptionsExtension>();

        // Assert
        Assert.False(options.IsSensitiveDataLoggingEnabled);
    }

    private static ServiceProvider CreateProvider()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddBudjetMasterDataProtection(CreateConfiguration(), APPLICATION_NAME);

        return services.BuildServiceProvider();
    }

    private static IConfiguration CreateConfiguration()
    {
        // Соединение с базой не открывается: тесты обращаются только к модели и параметрам служб.
        Dictionary<string, string?> settings = new()
        {
            [$"{BudjetMasterDataProtectionDbConnection.SECTION_NAME}:Host"] = "localhost",
            [$"{BudjetMasterDataProtectionDbConnection.SECTION_NAME}:Database"] = "unused",
            [$"{BudjetMasterDataProtectionDbConnection.SECTION_NAME}:UserName"] = "unused",
            [$"{BudjetMasterDataProtectionDbConnection.SECTION_NAME}:Password"] = "unused",
            [$"{BudjetMasterDataProtectionDbConnection.SECTION_NAME}:EnableSensitiveDataLogging"] = "true",
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }
}
