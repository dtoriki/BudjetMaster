using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к связям пользователь ↔ роль Identity с идентификаторами типа <see cref="Guid"/>.
/// </summary>
public interface IIdentityUserRolesContext : IIdentityUserRolesContext<IdentityUserEntity, IdentityUserRoleEntity, Guid, IdentityUserClaimEntity, IdentityRoleEntity, IdentityRoleClaimEntity, IdentityUserLoginEntity, IdentityUserTokenEntity, Guid>
{
}
