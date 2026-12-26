using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Janus.Mud.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения оформления Janus.
/// </summary>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует службы MudBlazor и перевод подписей, которые MudBlazor добавляет сам.
        /// </summary>
        /// <returns>Ту же коллекцию служб для построения цепочки вызовов.</returns>
        public IServiceCollection AddJanusMud()
        {
            services.AddMudServices();
            services.AddTransient<MudLocalizer, JanusMudLocalizer>();

            return services;
        }
    }
}
