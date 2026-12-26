using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Janus.Budget.Contracts;

namespace Janus.Budget.Mud;

/// <summary>
/// Выводит и читает суммы в рублях по правилам языка страницы.
/// </summary>
public static class MoneyText
{
    private const char MINUS = '\u2212';
    private const string CURRENCY = "\u00a0₽";

    /// <summary>
    /// Выводит сумму со знаком рубля. Копейки показаны, только если они есть.
    /// </summary>
    /// <param name="amount">Сумма.</param>
    /// <returns>Текст вида <c>1 250 ₽</c>.</returns>
    public static string Format(decimal amount)
    {
        return (amount < 0 ? MINUS.ToString() : string.Empty) + FormatNumber(Math.Abs(amount)) + CURRENCY;
    }

    /// <summary>
    /// Выводит изменение остатка: знак стоит и у прибавки, и у убыли.
    /// </summary>
    /// <param name="amount">Изменение.</param>
    /// <returns>Текст вида <c>+1 250 ₽</c>.</returns>
    public static string FormatChange(decimal amount)
    {
        return amount > 0 ? "+" + Format(amount) : Format(amount);
    }

    /// <summary>
    /// Выводит сумму без знака рубля, как её вводит пользователь.
    /// </summary>
    /// <param name="amount">Сумма.</param>
    /// <returns>Текст вида <c>1 250,5</c>.</returns>
    public static string FormatNumber(decimal amount)
    {
        return amount.ToString(decimal.Truncate(amount) == amount ? "N0" : "N2", CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Читает сумму, введённую пользователем. Пробелы не важны, копейки отделяет запятая или точка.
    /// </summary>
    /// <param name="text">Введённый текст.</param>
    /// <param name="amount">Сумма либо 0, если текст прочитать не удалось.</param>
    /// <returns>
    /// <see langword="true"/>, если текст — сумма не больше <see cref="BudgetLimits.AMOUNT_MAX"/> с точностью до копеек.
    /// Для пустого текста — <see langword="false"/>.
    /// </returns>
    public static bool TryParse([NotNullWhen(true)] string? text, out decimal amount)
    {
        string digits = Normalize(text);

        bool isParsed = decimal.TryParse(
            digits,
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out amount);

        if (isParsed && Math.Abs(amount) <= BudgetLimits.AMOUNT_MAX && decimal.Round(amount, BudgetLimits.AMOUNT_SCALE) == amount)
        {
            return true;
        }

        amount = 0;

        return false;
    }

    // Последний разделитель отделяет копейки. Если он повторяется или за ним ровно три цифры, это разделитель тысяч.
    private static string Normalize(string? text)
    {
        string compact = string.Concat((text ?? string.Empty).Where(symbol => !char.IsWhiteSpace(symbol))).Replace(MINUS, '-');
        int last = compact.LastIndexOfAny([',', '.']);
        if (last < 0)
        {
            return compact;
        }

        string whole = compact[..last];
        string fraction = compact[(last + 1)..];
        bool isGrouping = fraction.Length == 3 && whole.Trim('-', '0').Length > 0 && !whole.Contains(compact[last] == ',' ? '.' : ',');
        whole = whole.Replace(",", string.Empty).Replace(".", string.Empty);

        return isGrouping ? whole + fraction : $"{whole}.{fraction}";
    }
}
