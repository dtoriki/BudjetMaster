using System.Text.Json.Serialization;

namespace Janus.Budget.Contracts;

/// <summary>
/// Вид операции.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<OperationKind>))]
public enum OperationKind
{
    /// <summary>
    /// Расход: деньги ушли со счёта.
    /// </summary>
    Expense,

    /// <summary>
    /// Доход: деньги пришли на счёт.
    /// </summary>
    Income,

    /// <summary>
    /// Перевод между своими счетами: общая сумма денег не меняется.
    /// </summary>
    Transfer,
}
