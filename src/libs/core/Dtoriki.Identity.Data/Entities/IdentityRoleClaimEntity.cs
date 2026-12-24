namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность клейма роли Identity для ролей с идентификатором типа <see cref="Guid"/>.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityRoleClaimEntity : IdentityRoleClaimEntity<
    IdentityRoleClaimEntity,
    IdentityRoleEntity,
    IdentityUserEntity,
    IdentityUserClaimEntity,
    IdentityUserLoginEntity,
    IdentityUserTokenEntity,
    Guid>
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityRoleClaimEntity"/>.
    /// </summary>
    public IdentityRoleClaimEntity() : base()
    {
    }
}
