namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность пользовательского клейма Identity для пользователей с идентификатором типа <see cref="Guid"/>.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserClaimEntity : IdentityUserClaimEntity<
    IdentityUserClaimEntity,
    IdentityUserEntity,
    IdentityRoleEntity,
    IdentityRoleClaimEntity,
    IdentityUserLoginEntity,
    IdentityUserTokenEntity,
    Guid>
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityUserClaimEntity"/>.
    /// </summary>
    public IdentityUserClaimEntity() : base()
    {
    }
}
