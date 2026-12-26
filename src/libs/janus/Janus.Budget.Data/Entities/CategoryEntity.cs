using Dtoriki.Data.Core.Entities;
using Janus.Budget.Contracts;

namespace Janus.Budget.Data.Entities;

/// <summary>
/// Категория доходов или расходов, созданная пользователем.
/// </summary>
public sealed class CategoryEntity : EntityBase<Guid>
{
    /// <summary>
    /// Возвращает или задаёт идентификатор владельца.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Возвращает или задаёт вид операций, для которых предназначена категория.
    /// </summary>
    public OperationKind Kind { get; set; }

    /// <summary>
    /// Возвращает или задаёт название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="CategoryEntity"/>.
    /// </summary>
    public CategoryEntity() : base()
    {
    }
}
