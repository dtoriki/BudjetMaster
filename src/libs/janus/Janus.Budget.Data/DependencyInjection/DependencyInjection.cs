using System.Net.Security;
using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.Options;
using Dtoriki.Data.Npgsql.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Janus.Budget.Data.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для регистрации контекста бюджета.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public static class DependencyInjection
{
    private const string BUDGET_MIGRATION_ASSEMBLY_NAME = "Janus.Budget.Data.Migrations";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует <see cref="JanusBudgetContext"/> с подключением к PostgreSQL.
        /// </summary>
        /// <param name="configuration">Конфигурация приложения.</param>
        /// <param name="configSection">Имя секции с параметрами подключения либо <see langword="null"/> для <see cref="JanusBudgetDbConnection.SECTION_NAME"/>.</param>
        /// <param name="remoteCertificateValidationCallback">Проверка сертификата сервера. Обязательна, если включён <see cref="IEfContextConnectionString.UseSSL"/>.</param>
        /// <returns>Ту же коллекцию служб для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равен <see langword="null"/> либо не задана обязательная проверка сертификата.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если секция с параметрами подключения отсутствует или заполнена не полностью.</exception>
        public IServiceCollection AddJanusBudgetData(
            IConfiguration configuration,
            string? configSection = null,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            JanusBudgetDbConnection connectionStringOptions = services.AddNpgsqlConnectionStringOptions<JanusBudgetDbConnection>(
                configuration,
                configSection ?? JanusBudgetDbConnection.SECTION_NAME);

            services.ConfigureEfContext<JanusBudgetContext>(
                builder => builder.ConfigureNpgsqlDbContextOptionsBuilder(
                    connectionStringOptions,
                    remoteCertificateValidationCallback,
                    BUDGET_MIGRATION_ASSEMBLY_NAME,
                    JanusBudgetContext.SCHEMA_NAME));

            return services;
        }
    }
}
