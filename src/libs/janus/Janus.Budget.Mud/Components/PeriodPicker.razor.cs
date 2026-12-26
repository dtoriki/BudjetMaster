using Dtoriki.Blazor.Localization;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Выбор периода: стрелки сдвигают период на его длину, нажатие на название открывает готовые и свой периоды.
/// </summary>
public partial class PeriodPicker : LocalizedComponentBase<BudgetMudTexts>
{
    private const string ESCAPE_KEY = "Escape";

    private static readonly (BudgetPeriodKind Kind, string Key)[] _presets =
    [
        (BudgetPeriodKind.Day, BudgetMudTexts.PERIOD_DAY),
        (BudgetPeriodKind.Month, BudgetMudTexts.PERIOD_MONTH),
        (BudgetPeriodKind.ThreeMonths, BudgetMudTexts.PERIOD_THREE_MONTHS),
        (BudgetPeriodKind.SixMonths, BudgetMudTexts.PERIOD_SIX_MONTHS),
        (BudgetPeriodKind.TwelveMonths, BudgetMudTexts.PERIOD_TWELVE_MONTHS),
        (BudgetPeriodKind.All, BudgetMudTexts.PERIOD_ALL),
    ];

    private bool _isOpen;
    private DateTime? _from;
    private DateTime? _to;

    private DateTime MinDate => ToDateTime(FirstDay < Today ? FirstDay.Value : Today);

    private DateTime MaxDate => ToDateTime(Today);

    /// <summary>
    /// Возвращает или задаёт выбранный период.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public BudgetPeriod Period { get; set; } = BudgetPeriod.CurrentMonth;

    /// <summary>
    /// Возвращает или задаёт обработчик выбора периода.
    /// </summary>
    [Parameter]
    public EventCallback<BudgetPeriod> PeriodChanged { get; set; }

    /// <summary>
    /// Возвращает или задаёт сегодняшний день пользователя.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public DateOnly Today { get; set; }

    /// <summary>
    /// Возвращает или задаёт день самой ранней операции: раньше него показывать нечего.
    /// </summary>
    [Parameter]
    public DateOnly? FirstDay { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="PeriodPicker"/>.
    /// </summary>
    public PeriodPicker()
    {
    }

    private void Toggle()
    {
        _isOpen = !_isOpen;

        (DateOnly from, DateOnly to) = Period.GetRange(Today);
        DateTime fromDate = ToDateTime(from);
        _from = fromDate < MinDate ? MinDate : fromDate;
        _to = ToDateTime(to);
    }

    private void OnKeyDown(KeyboardEventArgs arguments)
    {
        if (arguments.Key == ESCAPE_KEY)
        {
            _isOpen = false;
        }
    }

    private async Task ApplyCustomAsync()
    {
        if (_from is not null && _to is not null)
        {
            await SelectAsync(BudgetPeriod.CreateCustom(DateOnly.FromDateTime(_from.Value), DateOnly.FromDateTime(_to.Value)));
        }
    }

    private async Task SelectAsync(BudgetPeriod period)
    {
        _isOpen = false;

        await PeriodChanged.InvokeAsync(period);
    }

    private static DateTime ToDateTime(DateOnly date)
    {
        return date.ToDateTime(TimeOnly.MinValue);
    }
}
