using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Dtoriki.Blazor.Localization;

/// <summary>
/// Базовый класс компонентов с переводимым текстом: такой компонент выводится заново, когда меняется язык страницы.
/// </summary>
/// <remarks>
/// Язык приходит каскадным параметром от <see cref="Components.LanguageProvider"/>. Без него компонент
/// выводится с текущей культурой. Введённые в компонент значения при смене языка сохраняются.
/// </remarks>
public abstract class LocalizedComponentBase : ComponentBase
{
    /// <summary>
    /// Возвращает или задаёт язык страницы.
    /// </summary>
    [CascadingParameter]
    protected CultureInfo? Culture { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="LocalizedComponentBase"/>.
    /// </summary>
    protected LocalizedComponentBase()
    {
    }

    /// <inheritdoc/>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (parameters.TryGetValue(nameof(Culture), out CultureInfo? culture))
        {
            CircuitCulture.Apply(culture);
        }

        return base.SetParametersAsync(parameters);
    }

    /// <summary>
    /// Делает язык страницы текущей культурой.
    /// </summary>
    /// <remarks>
    /// Операция, начатая до смены языка, завершается с прежней культурой, и с ней же выводится её итог.
    /// Метод вызывается перед чтением текста, который не проходит через словарь компонента.
    /// </remarks>
    protected void ApplyCulture()
    {
        CircuitCulture.Apply(Culture);
    }
}
