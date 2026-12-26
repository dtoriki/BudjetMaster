using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dtoriki.Blazor.Localization.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения смены языка на страницах Blazor Server.
/// </summary>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует словари и службы, которые применяют выбранный язык ко всем событиям страницы.
        /// </summary>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Доступные языки задаёт <c>RequestLocalizationOptions</c>, а язык запроса определяет <c>UseRequestLocalization</c>.
        /// </remarks>
        public IServiceCollection AddBlazorLocalization()
        {
            services.AddLocalization();
            services.TryAddScoped<CircuitCulture>();
            services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, CircuitCultureHandler>());

            return services;
        }
    }
}
