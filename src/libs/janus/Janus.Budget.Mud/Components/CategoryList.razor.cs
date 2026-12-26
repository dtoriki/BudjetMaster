using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Список категорий и кнопка новой категории.
/// </summary>
public partial class CategoryList : LocalizedComponentBase<BudgetMudTexts>
{
    /// <summary>
    /// Возвращает или задаёт категории в порядке показа.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<CategoryDetails> Categories { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт текст, который заменяет пустой список.
    /// </summary>
    [Parameter]
    public string? EmptyText { get; set; }

    /// <summary>
    /// Возвращает или задаёт обработчик нажатия на категорию.
    /// </summary>
    [Parameter]
    public EventCallback<CategoryDetails> OnSelect { get; set; }

    /// <summary>
    /// Возвращает или задаёт обработчик кнопки новой категории.
    /// </summary>
    [Parameter]
    public EventCallback OnCreate { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="CategoryList"/>.
    /// </summary>
    public CategoryList()
    {
    }
}
