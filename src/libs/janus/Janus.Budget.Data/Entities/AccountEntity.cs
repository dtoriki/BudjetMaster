using Dtoriki.Data.Core.Entities;

namespace Janus.Budget.Data.Entities;

/// <summary>
/// Счёт пользователя в рублях.
/// </summary>
public sealed class AccountEntity : EntityBase<Guid>
{
    /// <summary>
    /// Возвращает или задаёт идентификатор владельца.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Возвращает или задаёт название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт остаток до первой операции.
    /// </summary>
    public decimal OpeningBalance { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AccountEntity"/>.
    /// </summary>
    public AccountEntity() : base()
    {
    }
}
