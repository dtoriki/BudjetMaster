using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Dtoriki.BudjetMaster.ServiceDefaults;

/// <summary>
/// Предоставляет методы расширения для подключения стандартных Aspire-сервисов:
/// OpenTelemetry, health checks и service discovery.
/// </summary>
/// <remarks>
/// Методы предназначены для использования в стартап-классах, работающих по классической схеме
/// (<c>ConfigureServices</c> / <c>Configure</c>), без <c>WebApplicationBuilder</c>.
/// <list type="bullet">
///   <item><description><see cref="AddDefaultServices"/> — вызывать из <c>ConfigureServices</c>.</description></item>
///   <item><description><see cref="MapDefaultEndpoints"/> — вызывать из <c>UseEndpoints</c> в <c>Configure</c>.</description></item>
/// </list>
/// </remarks>
public static class ServiceDefaultsExtensions
{
    /// <summary>
    /// Регистрирует стандартные Aspire-сервисы: OpenTelemetry (трассировка и метрики),
    /// health checks и service discovery.
    /// </summary>
    /// <param name="services">Коллекция служб.</param>
    /// <param name="configuration">Конфигурация приложения. Используется для определения,
    /// задан ли адрес OTLP-экспортёра (<c>OTEL_EXPORTER_OTLP_ENDPOINT</c>).</param>
    /// <returns>Ту же коллекцию служб для построения цепочки вызовов.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="services"/>
    /// или <paramref name="configuration"/> равен <see langword="null"/>.</exception>
    public static IServiceCollection AddDefaultServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddServiceDiscovery();
        services.ConfigureHttpClientDefaults(http => http.AddServiceDiscovery());

        /*
         * OTLP-экспортёр подключается только когда Aspire (или любой другой оркестратор)
         * задаёт OTEL_EXPORTER_OTLP_ENDPOINT. При запуске без AppHost переменная не задана
         * и лишних зависимостей не появляется.
         */
        bool useOtlp = !string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        services
            .AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();

                if (useOtlp)
                {
                    metrics.AddOtlpExporter();
                }
            })
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (useOtlp)
                {
                    tracing.AddOtlpExporter();
                }
            });

        services.AddHealthChecks();

        return services;
    }

    /// <summary>
    /// Регистрирует стандартные Aspire health-check эндпоинты:
    /// <c>/health</c> (все проверки) и <c>/alive</c> (только проверки с тегом <c>live</c>).
    /// </summary>
    /// <param name="endpoints">Построитель маршрутов.</param>
    /// <returns>Тот же построитель маршрутов для построения цепочки вызовов.</returns>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="endpoints"/>
    /// равен <see langword="null"/>.</exception>
    public static IEndpointRouteBuilder MapDefaultEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapHealthChecks("/health");

        endpoints.MapHealthChecks("/alive", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("live")
        });

        return endpoints;
    }
}
