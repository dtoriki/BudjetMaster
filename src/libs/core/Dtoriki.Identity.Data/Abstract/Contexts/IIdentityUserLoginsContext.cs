using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к внешним логинам пользователей Identity с идентификатором типа <see cref="Guid"/>.
/// </summary>
public interface IIdentityUserLoginsContext : IIdentityUserLoginsContext<IdentityUserLoginEntity, IdentityUserEntity, IdentityUserClaimEntity, IdentityRoleEntity, IdentityRoleClaimEntity, IdentityUserTokenEntity, Guid>
{
}
