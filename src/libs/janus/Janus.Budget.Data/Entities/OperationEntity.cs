using Dtoriki.Data.Core.Entities;
using Janus.Budget.Contracts;

namespace Janus.Budget.Data.Entities;

/// <summary>
/// Доход, расход или перевод между счетами пользователя.
/// </summary>
/// <remarks>
/// Операция с будущей датой — плановый платёж.
/// </remarks>
public sealed class OperationEntity : EntityBase<Guid>
{
    /// <summary>
    /// Возвращает или задаёт идентификатор владельца.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Возвращает или задаёт вид операции.
    /// </summary>
    public OperationKind Kind { get; set; }

    /// <summary>
    /// Возвращает или задаёт день операции.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Возвращает или задаёт сумму. Она всегда больше нуля, направление определяет <see cref="Kind"/>.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Возвращает или задаёт счёт расхода или дохода, а для перевода — счёт, с которого он сделан.
    /// </summary>
    public Guid AccountId { get; set; }

    /// <summary>
    /// Возвращает или задаёт счёт, на который сделан перевод.
    /// </summary>
    public Guid? TargetAccountId { get; set; }

    /// <summary>
    /// Возвращает или задаёт идентификатор категории. У перевода категории нет.
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// Возвращает или задаёт категорию.
    /// </summary>
    public CategoryEntity? Category { get; set; }

    /// <summary>
    /// Возвращает или задаёт код вида торговой точки (MCC). У перевода его нет.
    /// </summary>
    public string? Mcc { get; set; }

    /// <summary>
    /// Возвращает или задаёт название.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="OperationEntity"/>.
    /// </summary>
    public OperationEntity() : base()
    {
    }
}
