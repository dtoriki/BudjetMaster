using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Dtoriki.Blazor.Localization;

/// <summary>
/// Базовый класс компонентов со словарём: тексты всегда читаются на языке страницы.
/// </summary>
/// <typeparam name="TTexts">Тип, по имени которого находятся файлы словаря.</typeparam>
public abstract class LocalizedComponentBase<TTexts> : LocalizedComponentBase
{
    /// <summary>
    /// Возвращает или задаёт словарь, который читает тексты на языке текущей культуры.
    /// </summary>
    [Inject]
    private IStringLocalizer<TTexts> CurrentCultureLocalizer { get; set; } = default!;

    /// <summary>
    /// Возвращает словарь компонента. Перед чтением язык страницы становится текущей культурой.
    /// </summary>
    protected IStringLocalizer Localizer
    {
        get
        {
            ApplyCulture();

            return CurrentCultureLocalizer;
        }
    }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="LocalizedComponentBase{TTexts}"/>.
    /// </summary>
    protected LocalizedComponentBase()
    {
    }
}
