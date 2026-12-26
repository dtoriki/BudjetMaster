using Dtoriki.Blazor.Localization.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Dtoriki.Blazor.Localization.Server.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для регистрации смены языка страниц Blazor Server.
/// </summary>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует словари и смену языка страниц Blazor Server без перезагрузки.
        /// </summary>
        /// <returns>Ту же коллекцию служб для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Доступные языки берутся из <see cref="RequestLocalizationOptions.SupportedUICultures"/>.
        /// </remarks>
        public IServiceCollection AddBlazorServerLocalization()
        {
            services.AddBlazorLocalization();
            services
                .AddOptions<BlazorLocalizationOptions>()
                .Configure<IOptions<RequestLocalizationOptions>>(
                    (options, request) => options.Languages = request.Value.SupportedUICultures?.ToArray() ?? []);
            services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, CircuitCultureHandler>());

            return services;
        }
    }
}
