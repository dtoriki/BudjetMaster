namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность токена пользователя Identity для пользователей с идентификатором типа <see cref="Guid"/>.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserTokenEntity : IdentityUserTokenEntity<
    IdentityUserTokenEntity,
    IdentityUserEntity,
    IdentityUserClaimEntity,
    IdentityRoleEntity,
    IdentityRoleClaimEntity,
    IdentityUserLoginEntity,
    Guid>
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityUserTokenEntity"/>.
    /// </summary>
    public IdentityUserTokenEntity() : base()
    {
    }
}
