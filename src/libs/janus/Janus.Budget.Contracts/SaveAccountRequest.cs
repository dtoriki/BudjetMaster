using System.ComponentModel.DataAnnotations;

namespace Janus.Budget.Contracts;

/// <summary>
/// Данные нового или изменяемого счёта.
/// </summary>
public sealed record SaveAccountRequest
{
    /// <summary>
    /// Возвращает или инициализирует название счёта.
    /// </summary>
    [Required]
    [StringLength(BudgetLimits.ACCOUNT_NAME_MAX_LENGTH)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Возвращает или инициализирует остаток до первой операции, в рублях.
    /// </summary>
    public decimal OpeningBalance { get; init; }
}
