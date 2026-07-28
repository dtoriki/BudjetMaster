namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность пользователя Identity с идентификатором типа <see cref="Guid"/>,
/// поддержкой мягкого удаления и аудита времени.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
/// <exception cref="FormatException"/>
public class IdentityUserEntity : IdentityUserEntity<
    IdentityUserEntity,
    IdentityUserClaimEntity,
    IdentityRoleEntity,
    IdentityRoleClaimEntity,
    IdentityUserLoginEntity,
    IdentityUserTokenEntity,
    Guid>
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityUserEntity"/>.
    /// </summary>
    public IdentityUserEntity() : base()
    {
    }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityUserEntity"/> с указанным именем пользователя.
    /// </summary>
    /// <param name="userName">Имя пользователя.</param>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="userName"/> пустой или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="userName"/> превышает 256 символов.</exception>
    public IdentityUserEntity(string userName) : base(userName)
    {
    }
}
