using Dtoriki.Data.Core.Context;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к клеймам ролей Identity.
/// </summary>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TUserLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TUserToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа роли.</typeparam>
public interface IIdentityRoleClaimsContext<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey> : IEfContext
    where TKey : IEquatable<TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
    where TUserLogin : IdentityUserLoginEntity<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>
    where TUserToken : IdentityUserTokenEntity<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>
{
    /// <summary>
    /// Возвращает набор клеймов ролей Identity.
    /// </summary>
    DbSet<TRoleClaim> RoleClaims { get; }
}
