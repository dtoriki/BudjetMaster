using Dtoriki.Mail.DependencyInjection;
using Janus.DataProtection.Data;
using Janus.DataProtection.Data.DependencyInjection;
using Janus.Mail.Data.DependencyInjection;
using Janus.Mail.Worker.Dispatch;
using Janus.ServiceDefaults;
using Microsoft.Extensions.Options;

namespace Janus.Mail.Worker;

/// <summary>
/// Настраивает службы приложения, которое отправляет письма из очереди. По HTTP доступны только проверки состояния.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class AppStartup
{
    private const string DISPATCHER_CHECK_NAME = "mail-dispatcher";

    private readonly IConfiguration _configuration;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AppStartup"/>.
    /// </summary>
    /// <param name="configuration">Конфигурация приложения.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="configuration"/> равна <see langword="null"/>.</exception>
    public AppStartup(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        _configuration = configuration;
    }

    /// <summary>
    /// Регистрирует службы приложения в DI-контейнере.
    /// </summary>
    /// <param name="services">Коллекция служб.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="services"/> равна <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Выбрасывается, если отсутствует секция с параметрами подключения к базе.</exception>
    public void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Письма зашифрованы приложениями, которые ставят их в очередь: для чтения нужны те же ключи и то же имя.
        services.AddJanusDataProtection(_configuration, JanusDataProtectionDefaults.APPLICATION_NAME);
        services.AddJanusMailQueue(_configuration);
        services.AddSmtpMailSender(_configuration);

        services
            .AddOptions<MailDispatcherOptions>()
            .Bind(_configuration.GetSection(MailDispatcherOptions.SECTION_NAME))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<MailDispatcherOptions>, MailDispatcherOptionsValidator>();

        services.AddSingleton<MailDispatcher>();
        services.AddHostedService(provider => provider.GetRequiredService<MailDispatcher>());

        services.AddDefaultServices(_configuration);
        services.AddHealthChecks().AddCheck<MailDispatcherHealthCheck>(DISPATCHER_CHECK_NAME);
    }

    /// <summary>
    /// Настраивает конвейер обработки запросов.
    /// </summary>
    /// <param name="application">Построитель конвейера приложения.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="application"/> равен <see langword="null"/>.</exception>
    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseRouting();
        application.UseEndpoints(endpoints => endpoints.MapDefaultEndpoints());
    }
}
