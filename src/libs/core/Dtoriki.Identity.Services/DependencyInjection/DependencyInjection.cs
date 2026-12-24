using Dtoriki.Identity.Services.Register;
using Dtoriki.Identity.Services.Sign;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dtoriki.Identity.Services.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для регистрации служб Identity в DI-контейнере.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Регистрирует службу регистрации и удаления пользователей.
        /// </summary>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Служба регистрируется с временем жизни scoped, поскольку зависит от
        /// <c>UserManager</c> и <c>RoleManager</c>, привязанных к области запроса.
        /// </remarks>
        public IServiceCollection AddIdentityRegisterServices()
        {
            services.TryAddScoped<IUserRegisterService, UserRegisterService>();

            return services;
        }

        /// <summary>
        /// Регистрирует службы проверки учётных данных и обмена одноразового токена входа на куку.
        /// </summary>
        /// <param name="configuration">Конфигурация, содержащая секцию <c>SignInTokenCache</c>. Может быть <see langword="null"/> — тогда применяются значения по умолчанию.</param>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        /// <remarks>
        /// Хранилище токенов регистрируется как singleton: токен, выданный одним запросом,
        /// должен быть доступен другому. Обработчик токена — scoped, поскольку зависит
        /// от менеджеров ASP.NET Core Identity.
        /// </remarks>
        public IServiceCollection AddSign(IConfiguration? configuration = null)
        {
            if (configuration is not null)
            {
                services.Configure<InMemorySignInTokenCacheOptions>(
                    configuration.GetSection(InMemorySignInTokenCacheOptions.SECTION_NAME));
            }
            else
            {
                services.AddOptions<InMemorySignInTokenCacheOptions>();
            }

            services.TryAddSingleton<ISignInTokenCache, InMemorySignInTokenCache>();
            services.TryAddScoped<ISignInTokenProcessor, SignInTokenProcessor>();
            services.TryAddScoped<ISignService, SignService>();

            return services;
        }
    }
}
