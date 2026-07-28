using Dtoriki.Identity.Data.Entities;

namespace Dtoriki.Identity.Data.Abstract.Contexts;

/// <summary>
/// Определяет контракт контекста доступа к токенам пользователей Identity с идентификатором типа <see cref="Guid"/>.
/// </summary>
public interface IIdentityUserTokensContext : IIdentityUserTokensContext<IdentityUserTokenEntity, IdentityUserEntity, IdentityUserClaimEntity, IdentityRoleEntity, IdentityRoleClaimEntity, IdentityUserLoginEntity, Guid>
{
}
