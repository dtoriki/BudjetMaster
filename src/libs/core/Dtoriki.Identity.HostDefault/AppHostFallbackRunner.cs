using Dtoriki.Hosting;
using Microsoft.Extensions.Hosting;

namespace Dtoriki.Identity.HostDefault;

/// <summary>
/// Запускает резервный хост приложения без выполнения миграций.
/// </summary>
/// <remarks>
/// Миграции намеренно пропускаются: резервный хост поднимается именно потому, что штатная
/// инициализация не завершилась, и попытка изменить схему в этом состоянии небезопасна.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="OperationCanceledException"/>
public sealed class AppHostFallbackRunner : IAppHostRunner
{
    private readonly IHost _host;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AppHostFallbackRunner"/>.
    /// </summary>
    /// <param name="host">Резервный хост приложения.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="host"/> равен <see langword="null"/>.</exception>
    public AppHostFallbackRunner(IHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        _host = host;
    }

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public Task RunHostAsync(CancellationToken cancellationToken = default)
    {
        return _host.RunAsync(cancellationToken);
    }
}
