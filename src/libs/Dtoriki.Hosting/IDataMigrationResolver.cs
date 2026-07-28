namespace Dtoriki.Hosting;

/// <summary>
/// Определяет контракт переноса и исправления данных после применения миграций схемы
/// и до старта основного хоста.
/// </summary>
/// <remarks>
/// Отделён от миграций схемы намеренно: правки данных нередко требуют повторного запуска,
/// зависят от прикладных служб и не должны попадать в сгенерированные EF Core миграции.
/// </remarks>
public interface IDataMigrationResolver
{
    /// <summary>
    /// Выполняет перенос или исправление данных, разрешая зависимости из переданного поставщика служб.
    /// </summary>
    /// <param name="serviceProvider">Поставщик служб области видимости, созданной вызывающей стороной.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после окончания операций переноса данных.</returns>
    Task MigrateDataAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default);
}
