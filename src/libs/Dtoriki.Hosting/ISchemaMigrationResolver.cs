namespace Dtoriki.Hosting;

/// <summary>
/// Определяет контракт применения миграций схемы базы данных перед стартом приложения.
/// </summary>
/// <remarks>
/// Реализация приводит структуру базы данных в актуальное состояние. Вызывается до
/// <see cref="IDataMigrationResolver"/>, поскольку исправления данных опираются на готовую схему.
/// </remarks>
public interface ISchemaMigrationResolver
{
    /// <summary>
    /// Применяет миграции схемы, разрешая зависимости из переданного поставщика служб.
    /// </summary>
    /// <param name="serviceProvider">Поставщик служб области видимости, созданной вызывающей стороной.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после применения миграций.</returns>
    Task MigrateSchemaAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default);
}
