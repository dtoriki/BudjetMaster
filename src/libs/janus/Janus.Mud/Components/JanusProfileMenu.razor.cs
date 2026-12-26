using System.Globalization;
using Dtoriki.Blazor.Localization;
using Janus.Mud.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Janus.Mud.Components;

/// <summary>
/// Меню профиля: имя и почта пользователя, выбор темы и языка, действия приложения.
/// </summary>
/// <remarks>
/// Размещается внутри <see cref="JanusThemeProvider"/> и поставщика языка, как и переключатели, которые в нём лежат.
/// </remarks>
public partial class JanusProfileMenu : LocalizedComponentBase<JanusMudTexts>
{
    private const string ESCAPE_KEY = "Escape";

    private bool _isOpen;

    private string Initial => string.IsNullOrWhiteSpace(Name)
        ? string.Empty
        : StringInfo.GetNextTextElement(Name.Trim()).ToUpper(CultureInfo.CurrentCulture);

    /// <summary>
    /// Возвращает или задаёт имя пользователя. Его первая буква стоит на кнопке меню.
    /// </summary>
    [Parameter]
    public string? Name { get; set; }

    /// <summary>
    /// Возвращает или задаёт адрес почты пользователя.
    /// </summary>
    [Parameter]
    public string? Email { get; set; }

    /// <summary>
    /// Возвращает или задаёт кнопки действий внизу меню.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusProfileMenu"/>.
    /// </summary>
    public JanusProfileMenu()
    {
    }

    private void Toggle()
    {
        _isOpen = !_isOpen;
    }

    private void OnKeyDown(KeyboardEventArgs arguments)
    {
        if (arguments.Key == ESCAPE_KEY)
        {
            _isOpen = false;
        }
    }
}
