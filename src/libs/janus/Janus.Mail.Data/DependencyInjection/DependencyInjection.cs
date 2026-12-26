using System.Net.Security;
using Dtoriki.Data.Core.Extensions;
using Dtoriki.Data.Core.Options;
using Dtoriki.Data.Npgsql.DependencyInjection;
using Dtoriki.Mail;
using Janus.Mail.Data.Queue;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Janus.Mail.Data.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения очереди писем в базе данных Janus.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ArgumentException"/>
/// <exception cref="InvalidOperationException"/>
public static class DependencyInjection
{
    private const string MAIL_MIGRATION_ASSEMBLY_NAME = "Janus.Mail.Data.Migrations";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует контекст <see cref="JanusMailContext"/>, очередь <see cref="IMailQueue"/> и её хранилище <see cref="IMailQueueStore"/>.
        /// </summary>
        /// <param name="configuration">Конфигурация, содержащая секцию с параметрами подключения.</param>
        /// <param name="configSection">Имя секции конфигурации. Если <see langword="null"/>, используется <see cref="JanusMailDbConnection.SECTION_NAME"/>.</param>
        /// <param name="remoteCertificateValidationCallback">Колбэк валидации SSL-сертификата сервера. Обязателен, если в конфигурации включён <see cref="IEfContextConnectionString.UseSSL"/>.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Письма шифруются через ASP.NET Core Data Protection. Приложения, которые ставят письма в очередь
        /// и отправляют их, должны использовать общие ключи и одно имя приложения.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равна <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается, если секция с параметрами подключения отсутствует.</exception>
        public IServiceCollection AddJanusMailQueue(
            IConfiguration configuration,
            string? configSection = null,
            RemoteCertificateValidationCallback? remoteCertificateValidationCallback = null)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            JanusMailDbConnection connectionStringOptions = services.AddNpgsqlConnectionStringOptions<JanusMailDbConnection>(
                configuration,
                configSection ?? JanusMailDbConnection.SECTION_NAME);

            services.ConfigureEfContext<JanusMailContext>(
                builder => builder.ConfigureNpgsqlDbContextOptionsBuilder(
                    connectionStringOptions,
                    remoteCertificateValidationCallback,
                    MAIL_MIGRATION_ASSEMBLY_NAME,
                    JanusMailContext.SCHEMA_NAME));

            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<LetterProtector>();
            services.TryAddSingleton<IMailQueue, DatabaseMailQueue>();
            services.TryAddScoped<IMailQueueStore, MailQueueStore>();

            return services;
        }
    }
}
