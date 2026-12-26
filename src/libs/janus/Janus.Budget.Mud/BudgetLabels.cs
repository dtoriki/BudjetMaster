using System.Globalization;
using Janus.Budget.Contracts;
using Janus.Budget.Mud.Resources;
using Microsoft.Extensions.Localization;

namespace Janus.Budget.Mud;

/*
 * Названия категорий, дат и периодов на языке страницы.
 */
internal static class BudgetLabels
{
    private const char SPACE = ' ';
    private const char NO_BREAK_SPACE = '\u00a0';

    public static string GetCategory(IStringLocalizer localizer, string? category)
    {
        return category ?? localizer[BudgetMudTexts.NO_CATEGORY];
    }

    public static string GetOperation(IStringLocalizer localizer, OperationDetails operation)
    {
        return operation.Title
            ?? (operation.Kind == OperationKind.Transfer ? localizer[BudgetMudTexts.TRANSFER] : GetCategory(localizer, operation.Category));
    }

    public static string GetDay(IStringLocalizer localizer, DateOnly date, DateOnly today)
    {
        return (date.DayNumber - today.DayNumber) switch
        {
            0 => localizer[BudgetMudTexts.TODAY],
            -1 => localizer[BudgetMudTexts.YESTERDAY],
            1 => localizer[BudgetMudTexts.TOMORROW],
            _ => GetDate(localizer, date, today),
        };
    }

    // Год показан, только если он не текущий.
    public static string GetDate(IStringLocalizer localizer, DateOnly date, DateOnly today)
    {
        string format = date.Year == today.Year
            ? CultureInfo.CurrentCulture.DateTimeFormat.MonthDayPattern
            : localizer[BudgetMudTexts.DATE_WITH_YEAR_FORMAT];

        return date.ToString(format, CultureInfo.CurrentCulture).Replace(SPACE, NO_BREAK_SPACE);
    }

    public static string GetPeriod(IStringLocalizer localizer, BudgetPeriod period, DateOnly today)
    {
        (DateOnly from, DateOnly to) = period.GetRange(today);

        return period.Kind switch
        {
            BudgetPeriodKind.All => localizer[BudgetMudTexts.PERIOD_ALL],
            BudgetPeriodKind.Day => Capitalize(GetDay(localizer, from, today)),
            BudgetPeriodKind.Month => Capitalize($"{GetMonth(from)} {from.Year}"),
            BudgetPeriodKind.Custom when from == to => Capitalize(GetDay(localizer, from, today)),
            BudgetPeriodKind.Custom => $"{from.ToString("d", CultureInfo.CurrentCulture)} – {to.ToString("d", CultureInfo.CurrentCulture)}",
            _ => Capitalize($"{GetMonth(from)}{(from.Year == to.Year ? string.Empty : $" {from.Year}")} – {GetMonth(to)} {to.Year}"),
        };
    }

    public static string GetChange(IStringLocalizer localizer, BudgetPeriodKind kind, decimal change)
    {
        string key = kind switch
        {
            BudgetPeriodKind.Day => BudgetMudTexts.CHANGE_DAY,
            BudgetPeriodKind.Month => BudgetMudTexts.CHANGE_MONTH,
            BudgetPeriodKind.ThreeMonths => BudgetMudTexts.CHANGE_THREE_MONTHS,
            BudgetPeriodKind.SixMonths => BudgetMudTexts.CHANGE_SIX_MONTHS,
            BudgetPeriodKind.TwelveMonths => BudgetMudTexts.CHANGE_TWELVE_MONTHS,
            BudgetPeriodKind.All => BudgetMudTexts.CHANGE_ALL,
            _ => BudgetMudTexts.CHANGE_CUSTOM,
        };

        return localizer[key, MoneyText.FormatChange(change)];
    }

    /*
     * Прогноз до ближайшего планового дохода, а если его нет — на весь показанный срок.
     * Остатки передаются начиная с сегодняшнего дня.
     */
    public static string GetForecast(
        IStringLocalizer localizer,
        IReadOnlyList<DailyBalance> balances,
        IReadOnlyList<OperationDetails> planned,
        DateOnly today)
    {
        if (planned.Count == 0)
        {
            return localizer[BudgetMudTexts.FORECAST_EMPTY];
        }

        DateOnly? incomeOn = planned
            .Where(operation => operation.Kind == OperationKind.Income && operation.Date <= balances[^1].Date)
            .Min(operation => (DateOnly?)operation.Date);
        DailyBalance lowest = balances
            .Where(balance => incomeOn is null || balance.Date < incomeOn)
            .MinBy(balance => balance.Balance)!;
        string lowestDay = GetDay(localizer, lowest.Date, today);
        string incomeDay = incomeOn is null ? string.Empty : GetDate(localizer, incomeOn.Value, today);

        return (incomeOn is not null, lowest.Balance < 0) switch
        {
            (true, true) => localizer[BudgetMudTexts.FORECAST_SHORT, incomeDay, MoneyText.Format(-lowest.Balance)],
            (true, false) => localizer[BudgetMudTexts.FORECAST_ENOUGH, incomeDay, lowestDay, MoneyText.Format(lowest.Balance)],
            (false, true) => localizer[BudgetMudTexts.FORECAST_SHORT_ON, GetDate(localizer, lowest.Date, today), MoneyText.Format(-lowest.Balance)],
            _ => localizer[BudgetMudTexts.FORECAST_LOWEST, lowestDay, MoneyText.Format(lowest.Balance)],
        };
    }

    private static string GetMonth(DateOnly date)
    {
        return CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(date.Month);
    }

    private static string Capitalize(string text)
    {
        return char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..];
    }
}
