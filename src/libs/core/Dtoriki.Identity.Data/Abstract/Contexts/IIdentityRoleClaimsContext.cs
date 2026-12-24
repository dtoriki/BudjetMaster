using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к клеймам ролей Identity с идентификатором роли типа <see cref="Guid"/>.
/// </summary>
public interface IIdentityRoleClaimsContext : IIdentityRoleClaimsContext<IdentityRoleClaimEntity, IdentityRoleEntity, IdentityUserEntity, IdentityUserClaimEntity, IdentityUserLoginEntity, IdentityUserTokenEntity, Guid>
{
}
