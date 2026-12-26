using System.Linq.Expressions;
using Dtoriki.Blazor.Localization;
using Dtoriki.Mud.Authentication.Resources;
using Microsoft.AspNetCore.Components;

namespace Dtoriki.Mud.Authentication.Components;

/// <summary>
/// Поле пароля с кнопкой, которая показывает и скрывает введённое значение.
/// </summary>
/// <remarks>
/// Кнопка доступна с клавиатуры и следует в порядке обхода сразу за полем.
/// </remarks>
public partial class PasswordField : LocalizedComponentBase<AuthenticationTexts>
{
    // Занимает в поле место под кнопку, чтобы длинный пароль не заходил под неё.
    private const string EMPTY_ICON = "<g></g>";

    /// <summary>
    /// Возвращает или задаёт пароль.
    /// </summary>
    [Parameter]
    public string? Value { get; set; }

    /// <summary>
    /// Возвращает или задаёт обратный вызов, выполняемый после изменения пароля.
    /// </summary>
    [Parameter]
    public EventCallback<string> ValueChanged { get; set; }

    /// <summary>
    /// Возвращает или задаёт выражение свойства модели, по которому проверяется значение.
    /// </summary>
    [Parameter]
    public Expression<Func<string>>? For { get; set; }

    /// <summary>
    /// Возвращает или задаёт подпись поля. Если она не задана, используется стандартная.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Возвращает или задаёт подсказку внутри пустого поля.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Возвращает или задаёт пояснение под полем.
    /// </summary>
    [Parameter]
    public string? HelperText { get; set; }

    /// <summary>
    /// Возвращает или задаёт значение атрибута <c>autocomplete</c>.
    /// </summary>
    [Parameter]
    public string Autocomplete { get; set; } = "current-password";

    /// <summary>
    /// Возвращает или задаёт признак обновления значения при каждом нажатии клавиши.
    /// </summary>
    [Parameter]
    public bool Immediate { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак недоступности поля и кнопки.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Возвращает или задаёт CSS-классы поля.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Возвращает или задаёт признак показа пароля открытым текстом.
    /// </summary>
    protected bool IsVisible { get; set; }

    /// <summary>
    /// Показывает скрытый пароль или скрывает показанный.
    /// </summary>
    protected void ToggleVisibility()
    {
        IsVisible = !IsVisible;
    }
}
