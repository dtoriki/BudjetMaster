/*
 * Этот файл сгенерирован с помощью Claude Opus (5.6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс DependencyInjection слоя данных Identity.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Строка подключения и секция параметров по умолчанию читаются под именем BudjetMasterDb.
 * 2. Явно переданное имя секции имеет приоритет над именем по умолчанию.
 */

using Dtoriki.BudjetMaster.Identity.Data;
using Dtoriki.BudjetMaster.Identity.Data.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dtoriki.BudjetMaster.Auth.Tests;

public partial class BudjetMasterIdentityDependencyInjectionTests
{
    private const string EXPECTED_HOST = "db.test";

    /*
     * Этот тест проверяет, что без явного имени секции используется строка подключения
     * с именем BudjetMasterDb, которую передаёт Aspire.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void AddBudjetMasterIdentityData_ReadsBudjetMasterDbConnectionString_WhenSectionIsNotSpecified()
    {
        // Arrange
        Dictionary<string, string?> settings = new()
        {
            ["ConnectionStrings:BudjetMasterDb"] = $"Host={EXPECTED_HOST};Database=unused",
        };

        // Act
        string connectionString = RegisterAndGetConnectionString(settings);

        // Assert
        Assert.Contains($"Host={EXPECTED_HOST};", connectionString);
    }

    /*
     * Этот тест проверяет, что параметры подключения берутся из секции BudjetMasterDb,
     * если имя секции не задано, и из указанной секции, если оно передано явно.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("BudjetMasterDb", null)]
    [InlineData("CustomDb", "CustomDb")]
    public void AddBudjetMasterIdentityData_ReadsExpectedSection(string sectionInSettings, string? configSection)
    {
        // Arrange
        Dictionary<string, string?> settings = new()
        {
            [$"{sectionInSettings}:Host"] = EXPECTED_HOST,
            [$"{sectionInSettings}:Database"] = "unused",
            [$"{sectionInSettings}:UserName"] = "unused",
            [$"{sectionInSettings}:Password"] = "unused",
        };

        // Act
        string connectionString = RegisterAndGetConnectionString(settings, configSection);

        // Assert
        Assert.Contains($"Host={EXPECTED_HOST};", connectionString);
    }

    private static string RegisterAndGetConnectionString(
        Dictionary<string, string?> settings,
        string? configSection = null)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        ServiceCollection services = new();
        services.AddBudjetMasterIdentityData(configuration, configSection);

        using ServiceProvider provider = services.BuildServiceProvider();

        return provider.GetRequiredService<BudjetMasterIdentityDbConnection>().ConnectionString;
    }
}
