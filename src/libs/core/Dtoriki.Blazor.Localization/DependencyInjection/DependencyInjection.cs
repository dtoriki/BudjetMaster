using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dtoriki.Blazor.Localization.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения смены языка на страницах Blazor.
/// </summary>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует словари и хранение выбранного языка.
        /// </summary>
        /// <returns>Ту же коллекцию служб для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Доступные языки задаёт <see cref="BlazorLocalizationOptions.Languages"/>.
        /// </remarks>
        public IServiceCollection AddBlazorLocalization()
        {
            services.AddLocalization();
            services.AddOptions<BlazorLocalizationOptions>();
            services.TryAddScoped<CircuitCulture>();

            return services;
        }
    }
}
