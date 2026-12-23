using Dtoriki.Identity.Data;
using Dtoriki.OpenIddict.Data.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dtoriki.BudjetMaster.Identity.Data;

/// <summary>
/// Контекст данных сервера авторизации BudjetMaster.
/// </summary>
/// <remarks>
/// Объединяет в одной базе данных таблицы ASP.NET Core Identity (пользователи, роли, связи, клеймы,
/// внешние логины, токены) и таблицы OpenIddict (приложения, авторизации, токены, области).
/// Все таблицы размещаются в схеме <see cref="SCHEMA_NAME"/>.
/// Бизнес-данные приложения в этом контексте не хранятся.
/// Идентификаторы сущностей OpenIddict имеют тип <see cref="Guid"/> — так же, как идентификаторы Identity.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ObjectDisposedException"/>
/// <exception cref="DbUpdateException"/>
/// <exception cref="DbUpdateConcurrencyException"/>
/// <exception cref="OperationCanceledException"/>
/// <exception cref="InvalidOperationException"/>
/// <exception cref="NotSupportedException"/>
public sealed class BudjetMasterIdentityContext : IdentityContextBase
{
    /// <summary>
    /// Имя схемы базы данных, в которой размещаются все таблицы контекста и история его миграций.
    /// </summary>
    public const string SCHEMA_NAME = "identity";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="BudjetMasterIdentityContext"/>.
    /// </summary>
    /// <param name="options">Параметры конфигурации контекста.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    public BudjetMasterIdentityContext(DbContextOptions<BudjetMasterIdentityContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="BudjetMasterIdentityContext"/> с логгером.
    /// </summary>
    /// <param name="options">Параметры конфигурации контекста.</param>
    /// <param name="logger">Логгер для записи событий контекста.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    public BudjetMasterIdentityContext(DbContextOptions<BudjetMasterIdentityContext> options, ILogger? logger)
        : base(options, logger)
    {
    }

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        _ = builder.HasDefaultSchema(SCHEMA_NAME);

        /*
         * Регистрация сущностей OpenIddict в той же модели, что и Identity.
         * Вызов обязателен и должен идти после базовой конфигурации Identity,
         * иначе таблицы приложений, авторизаций, токенов и областей не попадут в миграцию.
         */
        _ = builder.UseDtorikiOpenIddictEntities();
    }
}
