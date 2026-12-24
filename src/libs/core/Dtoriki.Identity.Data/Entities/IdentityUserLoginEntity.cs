namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность внешнего логина пользователя Identity для пользователей с идентификатором типа <see cref="Guid"/>.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserLoginEntity : IdentityUserLoginEntity<
    IdentityUserLoginEntity,
    IdentityUserEntity,
    IdentityUserClaimEntity,
    IdentityRoleEntity,
    IdentityRoleClaimEntity,
    IdentityUserTokenEntity,
    Guid>
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityUserLoginEntity"/>.
    /// </summary>
    public IdentityUserLoginEntity() : base()
    {
    }
}
