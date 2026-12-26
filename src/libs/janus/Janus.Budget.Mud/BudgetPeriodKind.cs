namespace Janus.Budget.Mud;

/// <summary>
/// Длина периода, за который показано движение денег.
/// </summary>
public enum BudgetPeriodKind
{
    /// <summary>
    /// Один день.
    /// </summary>
    Day,

    /// <summary>
    /// Календарный месяц.
    /// </summary>
    Month,

    /// <summary>
    /// Три календарных месяца.
    /// </summary>
    ThreeMonths,

    /// <summary>
    /// Шесть календарных месяцев.
    /// </summary>
    SixMonths,

    /// <summary>
    /// Двенадцать календарных месяцев.
    /// </summary>
    TwelveMonths,

    /// <summary>
    /// Всё время до сегодняшнего дня.
    /// </summary>
    All,

    /// <summary>
    /// Период, границы которого выбрал пользователь.
    /// </summary>
    Custom,
}
