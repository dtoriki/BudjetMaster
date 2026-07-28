using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к пользовательским клеймам Identity с идентификатором пользователя типа <see cref="Guid"/>.
/// </summary>
public interface IIdentityUserClaimsContext : IIdentityUserClaimsContext<IdentityUserClaimEntity, IdentityUserEntity, IdentityRoleEntity, IdentityRoleClaimEntity, IdentityUserLoginEntity, IdentityUserTokenEntity, Guid>
{
}
