namespace Dtoriki.Hosting;

/// <summary>
/// Определяет контракт запуска ранее построенного хоста приложения.
/// </summary>
/// <remarks>
/// Реализация отвечает за подготовительные шаги перед стартом (например, применение миграций)
/// и за корректную обработку токена отмены при остановке.
/// </remarks>
public interface IAppHostRunner
{
    /// <summary>
    /// Запускает хост и ожидает его остановки.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены для корректного завершения работы.</param>
    /// <returns>Задача, завершающаяся при остановке хоста.</returns>
    Task RunHostAsync(CancellationToken cancellationToken = default);
}
