using Dtoriki.Data.Core.Context;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к связям пользователь ↔ роль Identity.
/// </summary>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
/// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TUserLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TUserToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа пользователя и роли.</typeparam>
public interface IIdentityUserRolesContext<TUser, TUserRole, TUserRoleKey, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey> : IEfContext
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
    /// <summary>
    /// Возвращает набор связей пользователь ↔ роль Identity.
    /// </summary>
    DbSet<TUserRole> UserRoles { get; }
}
