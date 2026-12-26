using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Dtoriki.Mail.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения отправки писем.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует отправку писем по SMTP. Параметры проверяются при старте приложения.
        /// </summary>
        /// <param name="configuration">Конфигурация, содержащая секцию <c>Mail</c>.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равна <see langword="null"/>.</exception>
        public IServiceCollection AddSmtpMailSender(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            services
                .AddOptions<MailOptions>()
                .Bind(configuration.GetSection(MailOptions.SECTION_NAME))
                .ValidateOnStart();

            services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<MailOptions>, MailOptionsValidator>());
            services.TryAddSingleton<IMailSender, SmtpMailSender>();

            return services;
        }
    }
}
