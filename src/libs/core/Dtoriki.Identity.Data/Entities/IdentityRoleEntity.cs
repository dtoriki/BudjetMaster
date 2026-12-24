namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность роли Identity с идентификатором типа <see cref="Guid"/>,
/// поддержкой мягкого удаления и аудита времени.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityRoleEntity : IdentityRoleEntity<
    IdentityRoleEntity,
    IdentityRoleClaimEntity,
    IdentityUserEntity,
    IdentityUserClaimEntity,
    IdentityUserLoginEntity,
    IdentityUserTokenEntity,
    Guid>
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityRoleEntity"/>.
    /// </summary>
    public IdentityRoleEntity() : base()
    {
    }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityRoleEntity"/> с указанным именем роли.
    /// </summary>
    /// <param name="roleName">Имя роли.</param>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="roleName"/> пустой или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="roleName"/> превышает 256 символов.</exception>
    public IdentityRoleEntity(string roleName) : base(roleName)
    {
    }
}
