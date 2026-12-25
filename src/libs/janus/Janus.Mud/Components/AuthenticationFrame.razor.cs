using Microsoft.AspNetCore.Components;

namespace Janus.Mud.Components;

/// <summary>
/// Каркас страниц входа и регистрации на весь экран: рисунок, логотип, название, карточка и строка под ней.
/// </summary>
/// <remarks>
/// Карточкой становится <c>MudPaper</c>, размещённый в <see cref="ChildContent"/> на верхнем уровне:
/// каркас задаёт ему фон, рамку, скругление и отступы. Оформление содержит файл
/// <c>_content/Janus.Mud/janus.css</c>.
/// </remarks>
public partial class AuthenticationFrame : ComponentBase
{
    /// <summary>
    /// Возвращает или задаёт форму.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Возвращает или задаёт строку под карточкой.
    /// </summary>
    [Parameter]
    public RenderFragment? Footer { get; set; }
}
