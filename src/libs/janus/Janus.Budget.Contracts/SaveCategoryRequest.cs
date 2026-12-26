using System.ComponentModel.DataAnnotations;

namespace Janus.Budget.Contracts;

/// <summary>
/// Данные новой или изменяемой категории.
/// </summary>
public sealed record SaveCategoryRequest
{
    /// <summary>
    /// Возвращает или инициализирует вид операций: доход или расход. У существующей категории он не меняется.
    /// </summary>
    [EnumDataType(typeof(OperationKind))]
    public OperationKind Kind { get; init; }

    /// <summary>
    /// Возвращает или инициализирует название.
    /// </summary>
    [Required]
    [StringLength(BudgetLimits.CATEGORY_NAME_MAX_LENGTH)]
    public string Name { get; init; } = string.Empty;
}
