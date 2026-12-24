using System.Net.Security;
using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.Options;
using Dtoriki.Data.Npgsql.DependencyInjection;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dtoriki.BudjetMaster.DataProtection.Data.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для хранения ключей ASP.NET Core Data Protection в базе данных BudjetMaster.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="InvalidOperationException"/>
public static class DependencyInjection
{
    private const string DATA_PROTECTION_MIGRATION_ASSEMBLY_NAME = "Dtoriki.BudjetMaster.DataProtection.Data.Migrations";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует контекст <see cref="BudjetMasterDataProtectionContext"/> и настраивает
        /// ASP.NET Core Data Protection на хранение ключей в нём.
        /// </summary>
        /// <param name="configuration">Конфигурация, содержащая секцию с параметрами подключения.</param>
        /// <param name="applicationName">Имя приложения, изолирующее его защищённые данные от других приложений с тем же хранилищем ключей.</param>
        /// <param name="configSection">Имя секции конфигурации. Если <see langword="null"/>, используется <see cref="BudjetMasterDataProtectionDbConnection.SECTION_NAME"/>.</param>
        /// <param name="remoteCertificateValidationCallback">Колбэк валидации SSL-сертификата сервера. Обязателен, если в конфигурации включён <see cref="IEfContextConnectionString.UseSSL"/>.</param>
        /// <returns>Построитель Data Protection, через который можно подключить шифрование ключей.</returns>
        /// <remarks>
        /// Хранение во внешнем хранилище отключает шифрование ключей по умолчанию: без вызова одного из методов
        /// <c>ProtectKeysWith…</c> на возвращённом построителе ключи лежат в базе в открытом виде.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> или <paramref name="applicationName"/> равны <see langword="null"/>. При создании контекста — если включён SSL, а колбэк валидации не передан.</exception>
        /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="applicationName"/> пусто или состоит из пробелов.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если запрошенная секция конфигурации отсутствует.</exception>
        public IDataProtectionBuilder AddBudjetMasterDataProtection(
            IConfiguration configuration,
            string applicationName,
            string? configSection = null,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(applicationName);

            BudjetMasterDataProtectionDbConnection connectionStringOptions =
                services.AddNpgsqlConnectionStringOptions<BudjetMasterDataProtectionDbConnection>(
                    configuration,
                    configSection ?? BudjetMasterDataProtectionDbConnection.SECTION_NAME);

            services.ConfigureEfContext<BudjetMasterDataProtectionContext>(
                builder =>
                {
                    builder.ConfigureNpgsqlDbContextOptionsBuilder(
                        connectionStringOptions,
                        remoteCertificateValidationCallback,
                        DATA_PROTECTION_MIGRATION_ASSEMBLY_NAME,
                        BudjetMasterDataProtectionContext.SCHEMA_NAME);

                    /*
                     * Параметры SQL-команд этого контекста содержат сами ключи, поэтому в журнал
                     * они не выводятся, даже если для остальных контекстов такой вывод включён.
                     */
                    builder.EnableSensitiveDataLogging(false);
                });

            /*
             * Имя приложения задаётся явно: по умолчанию им служит путь к каталогу приложения,
             * и запуск из другой папки или контейнера не смог бы прочитать ранее выданные куки.
             */
            return services
                .AddDataProtection()
                .SetApplicationName(applicationName)
                .PersistKeysToDbContext<BudjetMasterDataProtectionContext>();
        }
    }
}
