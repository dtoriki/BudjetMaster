using Dtoriki.Identity.Services.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Dtoriki.Mud.Authentication.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения аутентификации на MudBlazor.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует службы MudBlazor, страницы аутентификации библиотеки и службы входа.
        /// </summary>
        /// <param name="configuration">Конфигурация приложения. Может быть <see langword="null"/> — тогда для хранилища токенов применяются значения по умолчанию.</param>
        /// <param name="configureOptions">Делегат настройки параметров страницы обмена токена.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Вызов <c>AddApplicationPart</c> обязателен: страница обмена токена находится
        /// в этой библиотеке, и без явного добавления части приложения хост её не обнаружит.
        /// </remarks>
        public IServiceCollection AddMudBlazorAuthentication(
            IConfiguration? configuration = null,
            Action<PerformLoginOptions>? configureOptions = null)
        {
            services.AddMudServices();

            services
                .AddRazorPages()
                .AddApplicationPart(typeof(DependencyInjection).Assembly);

            services.AddCascadingAuthenticationState();

            if (configureOptions is not null)
            {
                services.Configure(configureOptions);
            }
            else
            {
                services.AddOptions<PerformLoginOptions>();
            }

            services.AddSign(configuration);

            return services;
        }
    }
}
