using System.Net.Security;
using Dtoriki.Data.Core.Options;
using Dtoriki.Data.Npgsql.DependencyInjection;
using Dtoriki.Identity.Data.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Janus.Identity.Data.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для регистрации слоя данных Identity сервера авторизации Janus.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public static class DependencyInjection
{
    private const string IDENTITY_MIGRATION_ASSEMBLY_NAME = "Janus.Identity.Data.Migrations";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Возвращает имя сборки, содержащей миграции контекста <see cref="JanusIdentityContext"/>.
        /// </summary>
        public static string IdentityMigrationAssemblyName => IDENTITY_MIGRATION_ASSEMBLY_NAME;

        /// <summary>
        /// Регистрирует контекст <see cref="JanusIdentityContext"/> и все абстракции Identity,
        /// привязывая параметры подключения из конфигурации и настраивая провайдер Npgsql.
        /// </summary>
        /// <typeparam name="TConString">Тип опций подключения. По умолчанию используется <see cref="JanusIdentityDbConnection"/>.</typeparam>
        /// <param name="configuration">Конфигурация, содержащая секцию с параметрами подключения.</param>
        /// <param name="configSection">Имя секции конфигурации. Если <see langword="null"/>, используется имя типа <typeparamref name="TConString"/>.</param>
        /// <param name="remoteCertificateValidationCallback">Колбэк валидации SSL-сертификата сервера. Обязателен, если в конфигурации включён <see cref="IEfContextConnectionString.UseSSL"/>.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равен <see langword="null"/>, либо если включён SSL, а колбэк валидации не передан.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если запрошенная секция конфигурации отсутствует.</exception>
        public IServiceCollection AddJanusIdentityData<TConString>(
            IConfiguration configuration,
            string? configSection = null,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null)
            where TConString : class, IEfContextConnectionString, new()
        {
            ArgumentNullException.ThrowIfNull(configuration);

            TConString connectionStringOptions = services.AddNpgsqlConnectionStringOptions<TConString>(configuration, configSection);

            services.AddIdentityContext<JanusIdentityContext>(
                builder => builder.ConfigureNpgsqlDbContextOptionsBuilder(
                    connectionStringOptions,
                    remoteCertificateValidationCallback,
                    IDENTITY_MIGRATION_ASSEMBLY_NAME,
                    JanusIdentityContext.SCHEMA_NAME));

            return services;
        }

        /// <summary>
        /// Регистрирует контекст <see cref="JanusIdentityContext"/> с параметрами подключения
        /// типа <see cref="JanusIdentityDbConnection"/>.
        /// </summary>
        /// <param name="configuration">Конфигурация, содержащая секцию с параметрами подключения.</param>
        /// <param name="configSection">Имя секции конфигурации. Если <see langword="null"/>, используется <see cref="JanusIdentityDbConnection.SECTION_NAME"/>.</param>
        /// <param name="remoteCertificateValidationCallback">Колбэк валидации SSL-сертификата сервера.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равен <see langword="null"/>, либо если включён SSL, а колбэк валидации не передан.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если запрошенная секция конфигурации отсутствует.</exception>
        public IServiceCollection AddJanusIdentityData(
            IConfiguration configuration,
            string? configSection = null,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null)
        {
            return services.AddJanusIdentityData<JanusIdentityDbConnection>(
                configuration,
                configSection ?? JanusIdentityDbConnection.SECTION_NAME,
                remoteCertificateValidationCallback);
        }
    }
}
