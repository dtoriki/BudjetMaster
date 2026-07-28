using Dtoriki.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dtoriki.Identity.HostDefault;

/// <summary>
/// Построитель резервного хоста, поднимаемого, когда основной хост не удалось построить или запустить.
/// </summary>
/// <remarks>
/// Резервный хост отвечает кодом 503 на любой запрос и пишет причину сбоя в журнал.
/// Это отличает «приложение упало при старте» от «приложение недоступно по сети»:
/// балансировщик получает корректный ответ, а причина остаётся видимой в логах.
/// <para>
/// Текст исключения наружу не отдаётся — он может содержать строки подключения и другие секреты.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
public sealed class AppHostFallbackBuilder : IAppHostBuilder
{
    private const int SERVICE_UNAVAILABLE_STATUS_CODE = 503;

    private readonly Exception _startupException;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AppHostFallbackBuilder"/>.
    /// </summary>
    /// <param name="startupException">Исключение, из-за которого не удалось поднять основной хост.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="startupException"/> равно <see langword="null"/>.</exception>
    public AppHostFallbackBuilder(Exception startupException)
    {
        ArgumentNullException.ThrowIfNull(startupException);

        _startupException = startupException;
    }

    /// <inheritdoc/>
    public IHost BuildHost()
    {
        Exception startupException = _startupException;

        return Host.CreateDefaultBuilder()
            .ConfigureLogging(loggingBuilder => loggingBuilder.AddConsole())
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.Configure(applicationBuilder =>
                {
                    ILogger logger = applicationBuilder.ApplicationServices
                        .GetRequiredService<ILoggerFactory>()
                        .CreateLogger<AppHostFallbackBuilder>();

                    logger.LogCritical(startupException, "Основной хост не запущен, поднят резервный хост.");

                    applicationBuilder.Run(async context =>
                    {
                        context.Response.StatusCode = SERVICE_UNAVAILABLE_STATUS_CODE;
                        context.Response.ContentType = "text/plain; charset=utf-8";

                        await context.Response
                            .WriteAsync("Сервис временно недоступен: приложение не удалось запустить.")
                            .ConfigureAwait(false);
                    });
                });
            })
            .Build();
    }
}
