using Dtoriki.Blazor.Localization;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Переключатель вида главной страницы: «Поток» или «Время».
/// </summary>
public partial class HomeViewSwitch : LocalizedComponentBase<BudgetMudTexts>
{
    private const string ICON_STYLE = "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.7\" stroke-linecap=\"round\" stroke-linejoin=\"round\"";
    private const string FLOW_ICON = $"<path {ICON_STYLE} d=\"M2 5c6 0 5 5 8 5M2 10h8M2 15c6 0 5-5 8-5M10 10c4 0 3-5 8-5M10 10c4 0 3 5 8 5\"/>";
    private const string TIME_ICON = $"<path {ICON_STYLE} d=\"M2 14l4-3 3 1 4-7 5 3M10 2v16\"/>";

    private static readonly (HomeView View, string Key, string Icon)[] _views =
    [
        (HomeView.Flow, BudgetMudTexts.VIEW_FLOW, FLOW_ICON),
        (HomeView.Time, BudgetMudTexts.VIEW_TIME, TIME_ICON),
    ];

    /// <summary>
    /// Возвращает или задаёт выбранный вид.
    /// </summary>
    [Parameter]
    public HomeView Value { get; set; }

    /// <summary>
    /// Возвращает или задаёт обработчик выбора вида.
    /// </summary>
    [Parameter]
    public EventCallback<HomeView> ValueChanged { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="HomeViewSwitch"/>.
    /// </summary>
    public HomeViewSwitch()
    {
    }
}
