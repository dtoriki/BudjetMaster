using Dtoriki.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dtoriki.Identity.HostDefault;

/// <summary>
/// Запускает основной хост приложения, предварительно применяя миграции схемы и данных.
/// </summary>
/// <remarks>
/// Резолверы создаются фабриками, а не внедряются напрямую: это откладывает их создание
/// до момента, когда доступна область видимости служб, и позволяет резолверам зависеть
/// от служб с временем жизни scoped.
/// <para>
/// Миграции выполняются до <c>RunAsync</c>, поэтому приложение не начнёт принимать запросы
/// на неактуальной схеме.
/// </para>
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="OperationCanceledException"/>
public sealed class AppHostDefaultRunner : IAppHostRunner
{
    private readonly IHost _host;
    private readonly Func<ISchemaMigrationResolver>? _schemaMigrationResolverFactory;
    private readonly Func<IDataMigrationResolver>? _dataMigrationResolverFactory;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AppHostDefaultRunner"/>.
    /// </summary>
    /// <param name="host">Хост приложения, который будет запущен.</param>
    /// <param name="schemaMigrationResolverFactory">Фабрика резолвера миграций схемы. Если <see langword="null"/>, шаг пропускается.</param>
    /// <param name="dataMigrationResolverFactory">Фабрика резолвера миграций данных. Если <see langword="null"/>, шаг пропускается.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="host"/> равен <see langword="null"/>.</exception>
    public AppHostDefaultRunner(
        IHost host,
        Func<ISchemaMigrationResolver>? schemaMigrationResolverFactory = null,
        Func<IDataMigrationResolver>? dataMigrationResolverFactory = null)
    {
        ArgumentNullException.ThrowIfNull(host);

        _host = host;
        _schemaMigrationResolverFactory = schemaMigrationResolverFactory;
        _dataMigrationResolverFactory = dataMigrationResolverFactory;
    }

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public async Task RunHostAsync(CancellationToken cancellationToken = default)
    {
        await using (AsyncServiceScope scope = _host.Services.CreateAsyncScope())
        {
            IServiceProvider scopedServiceProvider = scope.ServiceProvider;

            if (_schemaMigrationResolverFactory is not null)
            {
                await _schemaMigrationResolverFactory()
                    .MigrateSchemaAsync(scopedServiceProvider, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (_dataMigrationResolverFactory is not null)
            {
                await _dataMigrationResolverFactory()
                    .MigrateDataAsync(scopedServiceProvider, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        await _host.RunAsync(cancellationToken).ConfigureAwait(false);
    }
}
