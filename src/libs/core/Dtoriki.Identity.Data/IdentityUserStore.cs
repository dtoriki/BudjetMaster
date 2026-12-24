using Dtoriki.Identity.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dtoriki.Identity.Data;

/// <summary>
/// Хранилище пользователей Identity для сущностей с суррогатными ключами.
/// </summary>
/// <typeparam name="TContext">Тип контекста Identity.</typeparam>
/// <remarks>
/// Базовое хранилище ищет связи с ролями и токены по составному первичному ключу. Здесь у этих сущностей
/// ключ суррогатный, поэтому поиск выполняется по значениям полей.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ObjectDisposedException"/>
/// <exception cref="OperationCanceledException"/>
public class IdentityUserStore<TContext> : UserStore<
    IdentityUserEntity,
    IdentityRoleEntity,
    TContext,
    Guid,
    IdentityUserClaimEntity,
    IdentityUserRoleEntity,
    IdentityUserLoginEntity,
    IdentityUserTokenEntity,
    IdentityRoleClaimEntity>
    where TContext : IdentityContextBase
{
    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityUserStore{TContext}"/>.
    /// </summary>
    /// <param name="context">Контекст Identity.</param>
    /// <param name="describer">Источник описаний ошибок Identity.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="context"/> равен <see langword="null"/>.</exception>
    public IdentityUserStore(TContext context, IdentityErrorDescriber? describer = null) : base(context, describer)
    {
    }

    /// <inheritdoc/>
    protected override async Task<IdentityUserRoleEntity?> FindUserRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        DbSet<IdentityUserRoleEntity> userRoles = Context.Set<IdentityUserRoleEntity>();

        // Сначала проверяются ещё не сохранённые записи: базовый FindAsync вёл себя так же.
        return userRoles.Local.FirstOrDefault(userRole => userRole.UserId == userId && userRole.RoleId == roleId)
            ?? await userRoles
                .FirstOrDefaultAsync(userRole => userRole.UserId == userId && userRole.RoleId == roleId, cancellationToken)
                .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    protected override async Task<IdentityUserTokenEntity?> FindTokenAsync(
        IdentityUserEntity user,
        string loginProvider,
        string name,
        CancellationToken cancellationToken)
    {
        Guid userId = user.Id;
        DbSet<IdentityUserTokenEntity> userTokens = Context.Set<IdentityUserTokenEntity>();

        return userTokens.Local.FirstOrDefault(token => token.UserId == userId && token.LoginProvider == loginProvider && token.Name == name)
            ?? await userTokens
                .FirstOrDefaultAsync(
                    token => token.UserId == userId && token.LoginProvider == loginProvider && token.Name == name,
                    cancellationToken)
                .ConfigureAwait(false);
    }
}
