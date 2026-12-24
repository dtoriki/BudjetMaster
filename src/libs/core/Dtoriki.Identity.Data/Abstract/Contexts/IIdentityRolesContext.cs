using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к ролям Identity с идентификатором типа <see cref="Guid"/>.
/// </summary>
public interface IIdentityRolesContext : IIdentityRolesContext<IdentityRoleEntity, IdentityRoleClaimEntity, IdentityUserEntity, IdentityUserClaimEntity, IdentityUserLoginEntity, IdentityUserTokenEntity, Guid>
{
}
