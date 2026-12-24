using Dtoriki.Identity.Data.Abstract.Contexts;
using Dtoriki.Identity.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dtoriki.Identity.Data;

/// <summary>
/// Базовый контекст Identity с идентификаторами типа <see cref="Guid"/>, агрегирующий доступ
/// к пользователям, ролям, связям пользователь ↔ роль, клеймам, внешним логинам и токенам.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ObjectDisposedException"/>
/// <exception cref="DbUpdateException"/>
/// <exception cref="DbUpdateConcurrencyException"/>
/// <exception cref="OperationCanceledException"/>
/// <exception cref="InvalidOperationException"/>
/// <exception cref="NotSupportedException"/>
public abstract class IdentityContextBase : IdentityContextBase<
        IdentityUserEntity,
        IdentityRoleEntity,
        IdentityUserClaimEntity,
        IdentityUserRoleEntity,
        Guid,
        IdentityUserLoginEntity,
        IdentityRoleClaimEntity,
        IdentityUserTokenEntity,
        Guid>,
    IIdentityContext
{
    /// <summary>
    /// Инициализирует новый экземпляр контекста с указанными параметрами.
    /// </summary>
    /// <param name="dbContextOptions">Параметры конфигурации контекста.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="dbContextOptions"/> равен <see langword="null"/>.</exception>
    protected IdentityContextBase(DbContextOptions dbContextOptions) : base(dbContextOptions)
    {
    }

    /// <summary>
    /// Инициализирует новый экземпляр контекста с указанными параметрами и логгером.
    /// </summary>
    /// <param name="dbContextOptions">Параметры конфигурации контекста.</param>
    /// <param name="logger">Логгер для записи событий контекста.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="dbContextOptions"/> равен <see langword="null"/>.</exception>
    protected IdentityContextBase(DbContextOptions dbContextOptions, ILogger? logger) : base(dbContextOptions, logger)
    {
    }
}
