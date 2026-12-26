namespace Janus.Budget.Mud;

/// <summary>
/// Период, за который показано движение денег.
/// </summary>
/// <remarks>
/// Период хранит не даты, а длину и сдвиг относительно сегодняшнего дня. Последний день никогда не позже сегодняшнего.
/// </remarks>
public sealed record BudgetPeriod
{
    /// <summary>
    /// Возвращает текущий календарный месяц.
    /// </summary>
    public static BudgetPeriod CurrentMonth { get; } = Create(BudgetPeriodKind.Month);

    /// <summary>
    /// Возвращает длину периода.
    /// </summary>
    public BudgetPeriodKind Kind { get; private init; }

    /// <summary>
    /// Возвращает сдвиг в периодах той же длины: 0 — текущий период, -1 — предыдущий.
    /// </summary>
    public int Offset { get; private init; }

    private DateOnly CustomFrom { get; init; }

    private DateOnly CustomTo { get; init; }

    private BudgetPeriod()
    {
    }

    /// <summary>
    /// Создаёт период указанной длины, который включает сегодняшний день.
    /// </summary>
    /// <param name="kind">Длина периода, кроме <see cref="BudgetPeriodKind.Custom"/>.</param>
    /// <returns>Период без сдвига.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="kind"/> равен <see cref="BudgetPeriodKind.Custom"/>.</exception>
    public static BudgetPeriod Create(BudgetPeriodKind kind)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(kind, BudgetPeriodKind.Custom);

        return new BudgetPeriod() { Kind = kind };
    }

    /// <summary>
    /// Создаёт период с указанными границами. Порядок границ не важен.
    /// </summary>
    /// <param name="first">Одна граница, входит в период.</param>
    /// <param name="second">Другая граница, входит в период.</param>
    /// <returns>Период пользователя.</returns>
    public static BudgetPeriod CreateCustom(DateOnly first, DateOnly second)
    {
        return new BudgetPeriod()
        {
            Kind = BudgetPeriodKind.Custom,
            CustomFrom = first < second ? first : second,
            CustomTo = first < second ? second : first,
        };
    }

    /// <summary>
    /// Сдвигает период на его длину.
    /// </summary>
    /// <param name="step">Число периодов: положительное — вперёд, отрицательное — назад.</param>
    /// <returns>Сдвинутый период. Период за всё время не сдвигается.</returns>
    public BudgetPeriod Shift(int step)
    {
        return Kind == BudgetPeriodKind.All ? this : this with { Offset = Offset + step };
    }

    /// <summary>
    /// Возвращает первый и последний день периода.
    /// </summary>
    /// <param name="today">Сегодняшний день пользователя.</param>
    /// <returns>Границы, обе входят в период.</returns>
    public (DateOnly From, DateOnly To) GetRange(DateOnly today)
    {
        (DateOnly from, DateOnly to) = Kind switch
        {
            BudgetPeriodKind.Day => (today.AddDays(Offset), today.AddDays(Offset)),
            BudgetPeriodKind.All => (DateOnly.MinValue, today),
            BudgetPeriodKind.Custom => GetCustomRange(),
            _ => GetMonthRange(today),
        };

        return (from, to < today ? to : today);
    }

    /// <summary>
    /// Проверяет, есть ли операции раньше периода.
    /// </summary>
    /// <param name="today">Сегодняшний день пользователя.</param>
    /// <param name="firstDay">День самой ранней операции либо <see langword="null"/>, если операций нет.</param>
    /// <returns><see langword="true"/>, если период можно сдвинуть назад.</returns>
    public bool CanMoveBack(DateOnly today, DateOnly? firstDay)
    {
        return Kind != BudgetPeriodKind.All && firstDay < GetRange(today).From;
    }

    /// <summary>
    /// Проверяет, заканчивается ли период раньше сегодняшнего дня.
    /// </summary>
    /// <param name="today">Сегодняшний день пользователя.</param>
    /// <returns><see langword="true"/>, если период можно сдвинуть вперёд.</returns>
    public bool CanMoveForward(DateOnly today)
    {
        return GetRange(today).To < today;
    }

    private (DateOnly From, DateOnly To) GetCustomRange()
    {
        int shift = Offset * (CustomTo.DayNumber - CustomFrom.DayNumber + 1);

        return (CustomFrom.AddDays(shift), CustomTo.AddDays(shift));
    }

    private (DateOnly From, DateOnly To) GetMonthRange(DateOnly today)
    {
        int length = Kind switch
        {
            BudgetPeriodKind.ThreeMonths => 3,
            BudgetPeriodKind.SixMonths => 6,
            BudgetPeriodKind.TwelveMonths => 12,
            _ => 1,
        };

        DateOnly afterLast = new DateOnly(today.Year, today.Month, 1).AddMonths(1 + (Offset * length));

        return (afterLast.AddMonths(-length), afterLast.AddDays(-1));
    }
}
