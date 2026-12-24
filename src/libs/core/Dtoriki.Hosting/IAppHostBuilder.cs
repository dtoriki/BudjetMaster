using Microsoft.Extensions.Hosting;

namespace Dtoriki.Hosting;

/// <summary>
/// Определяет контракт построения хоста приложения.
/// </summary>
/// <remarks>
/// Реализация возвращает полностью сконфигурированный <see cref="IHost"/>, готовый к запуску.
/// Разделение построения и запуска позволяет перехватить ошибку конфигурации до старта
/// и поднять резервный хост вместо аварийного завершения процесса.
/// </remarks>
public interface IAppHostBuilder
{
    /// <summary>
    /// Создаёт и возвращает сконфигурированный экземпляр хоста.
    /// </summary>
    /// <returns>Сконфигурированный экземпляр <see cref="IHost"/>.</returns>
    IHost BuildHost();
}
