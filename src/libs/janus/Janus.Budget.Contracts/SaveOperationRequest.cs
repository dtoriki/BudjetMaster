using System.ComponentModel.DataAnnotations;

namespace Janus.Budget.Contracts;

/// <summary>
/// Данные новой или изменяемой операции.
/// </summary>
public sealed record SaveOperationRequest
{
    /// <summary>
    /// Возвращает или инициализирует вид операции.
    /// </summary>
    [EnumDataType(typeof(OperationKind))]
    public OperationKind Kind { get; init; }

    /// <summary>
    /// Возвращает или инициализирует день операции. Будущий день означает плановый платёж.
    /// </summary>
    public DateOnly Date { get; init; }

    /// <summary>
    /// Возвращает или инициализирует сумму в рублях.
    /// </summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// Возвращает или инициализирует счёт расхода или дохода, а для перевода — счёт, с которого он сделан.
    /// </summary>
    public Guid AccountId { get; init; }

    /// <summary>
    /// Возвращает или инициализирует счёт, на который сделан перевод.
    /// </summary>
    public Guid? TargetAccountId { get; init; }

    /// <summary>
    /// Возвращает или инициализирует название категории дохода или расхода. Если такой категории нет, она создаётся.
    /// </summary>
    [StringLength(BudgetLimits.CATEGORY_NAME_MAX_LENGTH)]
    public string? Category { get; init; }

    /// <summary>
    /// Возвращает или инициализирует код вида торговой точки: четыре цифры либо <see langword="null"/>.
    /// </summary>
    public string? Mcc { get; init; }

    /// <summary>
    /// Возвращает или инициализирует название.
    /// </summary>
    [StringLength(BudgetLimits.OPERATION_TITLE_MAX_LENGTH)]
    public string? Title { get; init; }
}
