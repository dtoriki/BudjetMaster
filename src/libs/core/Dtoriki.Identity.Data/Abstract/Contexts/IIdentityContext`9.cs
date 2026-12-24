using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет агрегирующий контракт контекста Identity, объединяющий доступ к пользователям, ролям,
/// связям пользователь ↔ роль, клеймам пользователей и ролей, внешним логинам и токенам.
/// </summary>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа пользователя и роли.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
/// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи.</typeparam>
/// <typeparam name="TUserLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TUserToken">Тип сущности токена пользователя.</typeparam>
public interface IIdentityContext<TUser, TRole, TKey, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken> :
    IIdentityUsersContext<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>,
    IIdentityRolesContext<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>,
    IIdentityUserRolesContext<TUser, TUserRole, TUserRoleKey, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>,
    IIdentityUserClaimsContext<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>,
    IIdentityRoleClaimsContext<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>,
    IIdentityUserLoginsContext<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>,
    IIdentityUserTokensContext<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>
    where TKey : IEquatable<TKey>
    where TUserRoleKey : IEquatable<TUserRoleKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
    where TUserLogin : IdentityUserLoginEntity<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>
    where TUserToken : IdentityUserTokenEntity<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>
    where TUserRole : IdentityUserRoleEntity<TKey, TUserRoleKey>
{
}
