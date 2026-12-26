namespace Janus.Budget.Data.Entities;

/// <summary>
/// Запись справочника MCC, общего для всех пользователей: вид торговой точки.
/// </summary>
public sealed class MccEntity
{
    /// <summary>
    /// Возвращает или задаёт код из четырёх цифр. Он же ключ записи.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт название на русском языке.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт название на английском языке.
    /// </summary>
    public string EnglishName { get; set; } = string.Empty;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MccEntity"/>.
    /// </summary>
    public MccEntity()
    {
    }
}
