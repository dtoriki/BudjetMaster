using Dtoriki.Mail;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Janus.Mail.Layout.DependencyInjection;

/// <summary>
/// Предоставляет методы расширения для подключения оформления писем Janus.
/// </summary>
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Назначает <see cref="JanusMailLayout"/> оформлением писем вместо зарегистрированного ранее.
        /// </summary>
        /// <returns>Ту же коллекцию сервисов для построения цепочки вызовов.</returns>
        public IServiceCollection AddJanusMailLayout()
        {
            services.AddLocalization();

            return services.Replace(ServiceDescriptor.Singleton<IMailLayout, JanusMailLayout>());
        }
    }
}
