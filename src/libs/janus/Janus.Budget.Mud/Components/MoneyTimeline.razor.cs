using System.Globalization;
using Dtoriki.Blazor.Localization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.AspNetCore.Components;

namespace Janus.Budget.Mud.Components;

/// <summary>
/// Вид «Время»: остаток по дням до и после сегодняшнего дня и прогноз по плановым платежам.
/// </summary>
/// <exception cref="InvalidOperationException"/>
public partial class MoneyTimeline : LocalizedComponentBase<BudgetMudTexts>
{
    // Записи с массивами равны, только если равны ссылки, поэтому данные создаются один раз на набор остатков.
    private sealed record TimelineDrawing(decimal[] Offsets, int[] Changes, decimal[] Ticks, decimal Zero, int Today);

    /// <summary>
    /// Число дней, которое показано до сегодняшнего дня и после него.
    /// </summary>
    public const int DAYS_PER_SIDE = 14;

    private const int NEAR_AXIS_DAY = 7;
    private const int TIP_OPERATIONS = 5;

    // Края графика в процентах ширины, как в budget-canvas.js.
    private const double LEFT_EDGE = 4.5;
    private const double INNER_WIDTH = 91;

    private static readonly int[] _axisDays = [-11, -NEAR_AXIS_DAY, NEAR_AXIS_DAY, 11];

    private TimelineScale _scale = default!;
    private TimelineDrawing _drawing = default!;
    private TimelineMark[] _marks = [];
    private DailyBalance? _pointed;
    private IReadOnlyList<DailyBalance>? _shownBalances;

    private DailyBalance TodayBalance => Balances.Single(balance => balance.Date == Today);

    private OperationDetails[] Planned => Operations.Where(operation => operation.Date > Today && operation.Date <= Balances[^1].Date).ToArray();

    /// <summary>
    /// Возвращает или задаёт остатки по дням подряд, включая сегодняшний день.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<DailyBalance> Balances { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт операции за показанные дни.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<OperationDetails> Operations { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт сегодняшний день пользователя.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public DateOnly Today { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MoneyTimeline"/>.
    /// </summary>
    public MoneyTimeline()
    {
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">Выбрасывается, если среди остатков нет сегодняшнего дня.</exception>
    protected override void OnParametersSet()
    {
        if (ReferenceEquals(_shownBalances, Balances))
        {
            return;
        }

        if (Balances.All(balance => balance.Date != Today))
        {
            throw new InvalidOperationException($"{nameof(Balances)} должны включать день {nameof(Today)}.");
        }

        _shownBalances = Balances;
        _pointed = null;
        _marks = TimelineMark.Create(Operations, Today);
        _scale = TimelineScale.Create(Balances);
        _drawing = new TimelineDrawing(
            Balances.Select(balance => _scale.GetOffset(balance.Balance)).ToArray(),
            Balances.Select((balance, index) => index == 0 ? 0 : Math.Sign(balance.Balance - Balances[index - 1].Balance)).ToArray(),
            _scale.Ticks.Select(_scale.GetOffset).ToArray(),
            _scale.GetOffset(0),
            Today.DayNumber - Balances[0].Date.DayNumber);
    }

    private decimal GetBalance(DateOnly date)
    {
        return Balances.FirstOrDefault(balance => balance.Date == date)?.Balance ?? 0;
    }

    private string GetLeft(DateOnly date)
    {
        double share = (double)(date.DayNumber - Balances[0].Date.DayNumber) / (Balances.Count - 1);

        return string.Create(CultureInfo.InvariantCulture, $"left:{LEFT_EDGE + (share * INNER_WIDTH):0.###}%");
    }

    // Отступы 64 и 40 пикселей оставлены на холсте для отметки «Сегодня» и дат.
    private string GetTop(decimal value)
    {
        return string.Create(CultureInfo.InvariantCulture, $"top:calc(64px + (100% - 104px) * {_scale.GetOffset(value):0.####})");
    }

    private static decimal GetChange(OperationDetails operation)
    {
        return operation.Kind == OperationKind.Income ? operation.Amount : -operation.Amount;
    }

    private static string GetMarkClass(TimelineMark mark)
    {
        string direction = mark.Operation.Kind == OperationKind.Income ? "in" : "out";

        return $"budget-timeline__mark budget-timeline__mark--{direction}{(mark.IsMinor ? " budget-wide" : null)}";
    }
}
