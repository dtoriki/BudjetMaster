namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность связи пользователь ↔ роль Identity с идентификаторами типа <see cref="Guid"/>.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserRoleEntity : IdentityUserRoleEntity<Guid, Guid>
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityUserRoleEntity"/>.
    /// </summary>
    public IdentityUserRoleEntity() : base()
    {
    }
}
