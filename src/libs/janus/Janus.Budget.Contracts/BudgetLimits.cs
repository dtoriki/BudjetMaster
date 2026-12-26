namespace Janus.Budget.Contracts;

/// <summary>
/// Ограничения на данные бюджета, общие для API и форм ввода.
/// </summary>
public static class BudgetLimits
{
    /// <summary>
    /// Наибольшая длина названия счёта.
    /// </summary>
    public const int ACCOUNT_NAME_MAX_LENGTH = 40;

    /// <summary>
    /// Наибольшая длина названия категории.
    /// </summary>
    public const int CATEGORY_NAME_MAX_LENGTH = 40;

    /// <summary>
    /// Наибольшая длина названия операции.
    /// </summary>
    public const int OPERATION_TITLE_MAX_LENGTH = 80;

    /// <summary>
    /// Наибольшее число операций в одном ответе.
    /// </summary>
    public const int OPERATIONS_PAGE_MAX_SIZE = 200;

    /// <summary>
    /// Наибольшее число дней в отчёте об остатках.
    /// </summary>
    public const int BALANCE_MAX_DAYS = 366;

    /// <summary>
    /// Число знаков после запятой в сумме.
    /// </summary>
    public const int AMOUNT_SCALE = 2;

    /// <summary>
    /// Наибольшая сумма одной операции или начального остатка.
    /// </summary>
    public const decimal AMOUNT_MAX = 999_999_999.99m;
}
