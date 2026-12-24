using System.Reflection;
using Dtoriki.Extensions;
using Dtoriki.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dtoriki.Identity.HostDefault;

/// <summary>
/// Построитель основного хоста приложения: загружает конфигурацию из встроенных ресурсов сборки,
/// настраивает журналирование и веб-хост со стартап-классом <typeparamref name="TStartup"/>.
/// </summary>
/// <typeparam name="TStartup">Тип стартап-класса веб-приложения.</typeparam>
/// <remarks>
/// Конфигурация читается из ресурсов, а не из файлов на диске: так набор настроек не зависит
/// от рабочего каталога процесса и одинаково ведёт себя при запуске из среды разработки,
/// из опубликованного каталога и из контейнера.
/// <para>
/// Источники применяются в порядке возрастания приоритета: общий <c>appsettings.json</c>,
/// затем <c>appsettings.{Environment}.json</c>, затем переменные окружения. Поэтому окружение
/// переопределяет общую часть, а переменные окружения — обе, что позволяет держать секреты
/// вне сборки.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class AppHostDefaultBuilder<TStartup> : IAppHostBuilder
    where TStartup : class
{
    private const string APP_SETTINGS_RESOURCE = "appsettings.json";

    private readonly Assembly _resourceAssembly;
    private readonly string[] _args;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AppHostDefaultBuilder{TStartup}"/>.
    /// </summary>
    /// <param name="resourceAssembly">Сборка, содержащая встроенные файлы конфигурации.</param>
    /// <param name="args">Аргументы командной строки, передаваемые хосту.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="resourceAssembly"/> равна <see langword="null"/>.</exception>
    public AppHostDefaultBuilder(Assembly resourceAssembly, params string[] args)
    {
        ArgumentNullException.ThrowIfNull(resourceAssembly);

        _resourceAssembly = resourceAssembly;
        _args = args;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">Выбрасывается, если в сборке отсутствует ресурс <c>appsettings.json</c> либо ему соответствует несколько элементов.</exception>
    public IHost BuildHost()
    {
        return Host.CreateDefaultBuilder(_args)
            .ConfigureAppConfiguration((context, configurationBuilder) =>
            {
                // Источники по умолчанию читают файлы с диска — заменяем их встроенными ресурсами.
                configurationBuilder.Sources.Clear();

                Stream appSettingsStream = _resourceAssembly.LoadResourceAsStream(APP_SETTINGS_RESOURCE);
                if (ReferenceEquals(Stream.Null, appSettingsStream))
                {
                    throw new InvalidOperationException(
                        $"В сборке '{_resourceAssembly.GetName().Name}' отсутствует встроенный ресурс '{APP_SETTINGS_RESOURCE}'.");
                }

                configurationBuilder.AddJsonStream(appSettingsStream);

                string environmentResource = $"appsettings.{context.HostingEnvironment.EnvironmentName}.json";
                Stream environmentStream = _resourceAssembly.LoadResourceAsStream(environmentResource);
                if (!ReferenceEquals(Stream.Null, environmentStream))
                {
                    configurationBuilder.AddJsonStream(environmentStream);
                }

                configurationBuilder.AddEnvironmentVariables();
                configurationBuilder.AddCommandLine(_args);
            })
            .ConfigureLogging((context, loggingBuilder) =>
            {
                loggingBuilder.AddConfiguration(context.Configuration);
                loggingBuilder.AddConsole();
            })
            .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<TStartup>())
            .Build();
    }
}
