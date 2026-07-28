using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет агрегирующий контракт контекста Identity с идентификаторами типа <see cref="Guid"/>,
/// объединяющий доступ к пользователям, ролям, связям пользователь ↔ роль, клеймам, внешним логинам и токенам.
/// </summary>
public interface IIdentityContext :
    IIdentityContext<IdentityUserEntity, IdentityRoleEntity, Guid, IdentityUserClaimEntity, IdentityUserRoleEntity, Guid, IdentityUserLoginEntity, IdentityRoleClaimEntity, IdentityUserTokenEntity>,
    IIdentityUsersContext,
    IIdentityRolesContext,
    IIdentityUserRolesContext,
    IIdentityUserClaimsContext,
    IIdentityRoleClaimsContext,
    IIdentityUserLoginsContext,
    IIdentityUserTokensContext
{
}
