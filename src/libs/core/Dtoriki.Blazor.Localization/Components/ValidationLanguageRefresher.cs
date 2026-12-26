using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Dtoriki.Blazor.Localization.Components;

/// <summary>
/// Переводит уже показанные ошибки полей, когда меняется язык страницы.
/// </summary>
/// <remarks>
/// Размещается внутри <see cref="EditForm"/>. Заново проверяются только поля, у которых есть ошибка:
/// нетронутые поля остаются без сообщений.
/// </remarks>
/// <exception cref="InvalidOperationException"/>
public sealed class ValidationLanguageRefresher : LocalizedComponentBase
{
    private CultureInfo? _shownCulture;

    /// <summary>
    /// Возвращает или задаёт состояние формы.
    /// </summary>
    [CascadingParameter]
    private EditContext? EditContext { get; set; }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">Выбрасывается, если компонент размещён вне формы.</exception>
    protected override void OnParametersSet()
    {
        if (EditContext is null)
        {
            throw new InvalidOperationException($"{nameof(ValidationLanguageRefresher)} размещается внутри {nameof(EditForm)}.");
        }

        bool isChanged = _shownCulture is not null && !_shownCulture.Equals(Culture);
        _shownCulture = Culture;

        if (!isChanged)
        {
            return;
        }

        FieldIdentifier[] invalidFields = EditContext.Model.GetType()
            .GetProperties()
            .Select(property => EditContext.Field(property.Name))
            .Where(field => EditContext.GetValidationMessages(field).Any())
            .ToArray();

        foreach (FieldIdentifier field in invalidFields)
        {
            EditContext.NotifyFieldChanged(field);
        }
    }
}
