using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к пользователям Identity с идентификатором типа <see cref="Guid"/>.
/// </summary>
public interface IIdentityUsersContext : IIdentityUsersContext<IdentityUserEntity, IdentityUserClaimEntity, IdentityRoleEntity, IdentityRoleClaimEntity, IdentityUserLoginEntity, IdentityUserTokenEntity, Guid>
{
}
