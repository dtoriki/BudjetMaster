using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Dtoriki.Data.Core.Entities;
using Dtoriki.Identity.Data.Abstract.Contexts;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Data.FluentConfigurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dtoriki.Identity.Data;

/// <summary>
/// Базовый контекст Identity, отвечающий за управление транзакциями, аудит временных меток
/// и каскадное мягкое удаление связанных сущностей.
/// </summary>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TUserRole">Тип сущности связи пользователь ↔ роль.</typeparam>
/// <typeparam name="TUserRoleKey">Тип суррогатного ключа связи пользователь ↔ роль.</typeparam>
/// <typeparam name="TUserLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TUserToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа пользователя и роли.</typeparam>
/// <remarks>
/// Контекст автоматически обновляет метки <c>CreatedAtUtc</c> и <c>LastUpdatedAtUtc</c> у сущностей,
/// реализующих <see cref="IEntity"/>, и реализует каскадное мягкое удаление для типов,
/// реализующих <see cref="ISoftDeletableEntity"/>:
/// <list type="bullet">
///   <item><description><see cref="DeleteBehavior.Cascade"/> — рекурсивно помечает связанные зависимые сущности как удалённые.</description></item>
///   <item><description><see cref="DeleteBehavior.SetNull"/> — обнуляет внешние ключи у связанных зависимых сущностей.</description></item>
///   <item><description><see cref="DeleteBehavior.Restrict"/> — не поддерживается для мягкого удаления и приводит к <see cref="NotSupportedException"/>.</description></item>
/// </list>
/// Обработка навигаций выполняется до вызова базового <c>SaveChanges</c>, поэтому исключения могут
/// возникнуть раньше фактического обращения к базе данных.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="ObjectDisposedException"/>
/// <exception cref="DbUpdateException"/>
/// <exception cref="DbUpdateConcurrencyException"/>
/// <exception cref="OperationCanceledException"/>
/// <exception cref="InvalidOperationException"/>
/// <exception cref="NotSupportedException"/>
public abstract class IdentityContextBase<TUser, TRole, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken, TKey> :
    IdentityDbContext<TUser, TRole, TKey, TUserClaim, TUserRole, TUserLogin, TRoleClaim, TUserToken>,
    IIdentityContext<TUser, TRole, TKey, TUserClaim, TUserRole, TUserRoleKey, TUserLogin, TRoleClaim, TUserToken>
    where TKey : IEquatable<TKey>
    where TUserRoleKey : IEquatable<TUserRoleKey>
    where TUserToken : IdentityUserTokenEntity<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>
    where TUserLogin : IdentityUserLoginEntity<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>
    where TUserRole : IdentityUserRoleEntity<TKey, TUserRoleKey>
{
    // Кэш скомпилированных делегатов установки свойств. Ключ — пара (тип, имя свойства).
    private static readonly MemoryCache _propertySettersCache = new(new MemoryCacheOptions());

    private const int PROPERTY_SETTER_CACHE_SLIDING_EXPIRATION_MINUTES = 30;

    private readonly ILogger _logger;
    private readonly ILoggerFactory? _loggerFactory;

    private bool _isDisposed;

    /// <summary>
    /// Инициализирует новый экземпляр контекста с указанными параметрами.
    /// </summary>
    /// <param name="options">Параметры конфигурации контекста.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    protected IdentityContextBase(DbContextOptions options)
        : this(options, logger: null)
    {
    }

    /// <summary>
    /// Инициализирует новый экземпляр контекста с указанными параметрами и логгером.
    /// </summary>
    /// <param name="options">Параметры конфигурации контекста.</param>
    /// <param name="logger">Логгер для записи событий контекста. Если <see langword="null"/>, используется логгер-заглушка.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    protected IdentityContextBase(DbContextOptions options, ILogger? logger)
        : base(options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (logger is null)
        {
            // NullLoggerFactory не требует дополнительных пакетов и не выводит логи по умолчанию.
            ILoggerFactory loggerFactory = NullLoggerFactory.Instance;
            _loggerFactory = loggerFactory;
            _logger = loggerFactory.CreateLogger(GetType());

            return;
        }

        _logger = logger;
        _loggerFactory = null;
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    public IDbContextTransaction BeginTransaction()
    {
        DisposeCheck();

        _logger.LogDebug("Начало транзакции (синхронно).");

        return Database.BeginTransaction();
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        DisposeCheck();

        _logger.LogDebug("Начало транзакции (асинхронно).");

        return Database.BeginTransactionAsync(cancellationToken);
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    /// <exception cref="DbUpdateException">Выбрасывается при ошибке сохранения изменений в базе данных.</exception>
    /// <exception cref="DbUpdateConcurrencyException">Выбрасывается при конфликте параллелизма.</exception>
    /// <exception cref="NotSupportedException">Выбрасывается при попытке мягкого удаления связи с поведением <see cref="DeleteBehavior.Restrict"/>.</exception>
    public override int SaveChanges()
    {
        DisposeCheck();

        return base.SaveChanges();
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    /// <exception cref="DbUpdateException">Выбрасывается при ошибке сохранения изменений в базе данных.</exception>
    /// <exception cref="DbUpdateConcurrencyException">Выбрасывается при конфликте параллелизма.</exception>
    /// <exception cref="NotSupportedException">Выбрасывается при попытке мягкого удаления связи с поведением <see cref="DeleteBehavior.Restrict"/>.</exception>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        DisposeCheck();

        List<EntityEntry> softDeletedEntries = UpdateEntityTimestamps();

        int result = base.SaveChanges(acceptAllChangesOnSuccess);

        DetachSoftDeleted(softDeletedEntries, acceptAllChangesOnSuccess);

        _logger.LogDebug("SaveChanges завершён (синхронно). Сохранено записей: {Count}.", result);

        return result;
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    /// <exception cref="DbUpdateException">Выбрасывается при ошибке сохранения изменений в базе данных.</exception>
    /// <exception cref="DbUpdateConcurrencyException">Выбрасывается при конфликте параллелизма.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    /// <exception cref="NotSupportedException">Выбрасывается при попытке мягкого удаления связи с поведением <see cref="DeleteBehavior.Restrict"/>.</exception>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        DisposeCheck();

        return base.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    /// <exception cref="DbUpdateException">Выбрасывается при ошибке сохранения изменений в базе данных.</exception>
    /// <exception cref="DbUpdateConcurrencyException">Выбрасывается при конфликте параллелизма.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    /// <exception cref="NotSupportedException">Выбрасывается при попытке мягкого удаления связи с поведением <see cref="DeleteBehavior.Restrict"/>.</exception>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        DisposeCheck();

        List<EntityEntry> softDeletedEntries = await UpdateEntityTimestampsAsync(cancellationToken).ConfigureAwait(false);

        int result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken).ConfigureAwait(false);

        DetachSoftDeleted(softDeletedEntries, acceptAllChangesOnSuccess);

        _logger.LogDebug("SaveChangesAsync завершён. Сохранено записей: {Count}.", result);

        return result;
    }

    /// <inheritdoc/>
    public override void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        try
        {
            base.Dispose();
        }
        finally
        {
            DisposeLoggerFactory();
            GC.SuppressFinalize(this);
            _isDisposed = true;
        }
    }

    /// <inheritdoc/>
    public override async ValueTask DisposeAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        try
        {
            await base.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            DisposeLoggerFactory();
            GC.SuppressFinalize(this);
            _isDisposed = true;
        }
    }

    /// <summary>
    /// Конфигурирует модель данных контекста.
    /// </summary>
    /// <param name="builder">Построитель модели.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="builder"/> равен <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        DisposeCheck();

        base.OnModelCreating(builder);

        _ = ApplyConfigurations(builder);
    }

    /// <summary>
    /// Применяет стандартный набор Fluent-конфигураций Identity к построителю модели.
    /// </summary>
    /// <param name="builder">Построитель модели, к которому применяются конфигурации.</param>
    /// <returns>Тот же построитель модели для построения цепочки вызовов.</returns>
    protected virtual ModelBuilder ApplyConfigurations(ModelBuilder builder)
    {
        builder
            .ApplyConfiguration(
                new IdentityUserEntityConfiguration<TUser, TUserRole, TUserClaim, TRole, TRoleClaim, TUserLogin, TUserToken, TKey, TUserRoleKey>(
                    new IdentityUserRoleEntityConfiguration<TUserRole, TKey, TUserRoleKey>()))
            .ApplyConfiguration(
                new IdentityRoleEntityConfiguration<TRole, TUserRole, TRoleClaim, TUser, TUserClaim, TUserLogin, TUserToken, TKey, TUserRoleKey>(
                    new IdentityUserRoleEntityConfiguration<TUserRole, TKey, TUserRoleKey>()))
            .ApplyConfiguration(
                new IdentityUserClaimEntityConfiguration<TUserClaim, TUser, TRole, TRoleClaim, TUserLogin, TUserToken, TKey>())
            .ApplyConfiguration(
                new IdentityRoleClaimEntityConfiguration<TRoleClaim, TRole, TUser, TUserClaim, TUserLogin, TUserToken, TKey>())
            .ApplyConfiguration(
                new IdentityUserLoginEntityConfiguration<TUserLogin, TUser, TUserClaim, TRole, TRoleClaim, TUserToken, TKey>())
            .ApplyConfiguration(
                new IdentityUserTokenEntityConfiguration<TUserToken, TUser, TUserClaim, TRole, TRoleClaim, TUserLogin, TKey>());

        return builder;
    }

    /// <summary>
    /// Проверяет, не был ли текущий контекст освобождён.
    /// </summary>
    /// <exception cref="ObjectDisposedException">Выбрасывается, если контекст уже освобождён.</exception>
    protected void DisposeCheck()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
    }

    private static string GetEntryKey(EntityEntry entry)
    {
        const string NULL_VALUE = "<null>";

        IKey? primaryKey = entry.Metadata.FindPrimaryKey();
        if (primaryKey is null)
        {
            return $"{entry.Entity.GetType().FullName}:{RuntimeHelpers.GetHashCode(entry.Entity)}";
        }

        object[] values = primaryKey
            .Properties
            .Select(property => entry.Property(property.Name).CurrentValue ?? NULL_VALUE)
            .ToArray();

        return $"{entry.Entity.GetType().FullName}:{string.Join(",", values)}";
    }

    private static Action<object, object?>? GetPropertySetter(Type targetType, string propertyName)
    {
        (Type TargetType, string PropertyName) cacheKey = (targetType, propertyName);

        return _propertySettersCache.GetOrCreate(
            cacheKey,
            cacheEntry =>
            {
                cacheEntry.SetSlidingExpiration(TimeSpan.FromMinutes(PROPERTY_SETTER_CACHE_SLIDING_EXPIRATION_MINUTES));

                PropertyInfo? property = targetType.GetProperty(propertyName);
                if (property is null || !property.CanWrite)
                {
                    return default(Action<object, object?>);
                }

                // Установка null в не-nullable значимый тип не поддерживается.
                Type propertyType = property.PropertyType;
                if (propertyType.IsValueType && Nullable.GetUnderlyingType(propertyType) is null)
                {
                    return default(Action<object, object?>);
                }

                MethodInfo? setMethod = property.SetMethod ?? property.GetSetMethod(nonPublic: true);
                if (setMethod is null)
                {
                    return default(Action<object, object?>);
                }

                ParameterExpression targetParameter = Expression.Parameter(typeof(object), "target");
                ParameterExpression valueParameter = Expression.Parameter(typeof(object), "value");

                Expression targetCast = Expression.Convert(targetParameter, property.DeclaringType ?? targetType);
                Expression valueCast = Expression.Convert(valueParameter, propertyType);

                MethodCallExpression call = Expression.Call(targetCast, setMethod, valueCast);

                Expression<Action<object, object?>> lambda = Expression.Lambda<Action<object, object?>>(call, targetParameter, valueParameter);

                return lambda.Compile();
            });
    }

    private static void SetForeignKeyToNull(object entity, IForeignKey foreignKey)
    {
        Type entityType = entity.GetType();
        foreach (IProperty property in foreignKey.Properties)
        {
            Action<object, object?>? setter = GetPropertySetter(entityType, property.Name);
            if (setter is not null)
            {
                setter(entity, null);

                continue;
            }

            // Резервный путь через рефлексию для свойств, не покрытых кэшем делегатов.
            PropertyInfo? clrProperty = entityType.GetProperty(property.Name);
            if (clrProperty is null || !clrProperty.CanWrite)
            {
                continue;
            }

            Type clrPropertyType = clrProperty.PropertyType;
            if (clrPropertyType.IsValueType && Nullable.GetUnderlyingType(clrPropertyType) is null)
            {
                continue;
            }

            clrProperty.SetValue(entity, null);
        }
    }

    private static void UpdateTimestamps(object entryEntity, EntityState state, DateTime utcNow)
    {
        if (entryEntity is not IEntity entity)
        {
            return;
        }

        if (state is EntityState.Added)
        {
            if (entity.CreatedAtUtc == default)
            {
                entity.SetCreated(utcNow);
            }

            if (entity.LastUpdatedAtUtc < entity.CreatedAtUtc)
            {
                entity.Touch();
            }

            return;
        }

        if (state is EntityState.Modified)
        {
            entity.Touch();
        }
    }

    private void DisposeLoggerFactory()
    {
        if (_loggerFactory is not IDisposable disposableFactory)
        {
            return;
        }

        try
        {
            disposableFactory.Dispose();
        }
        catch (ObjectDisposedException)
        {
            // Фабрика уже освобождена — состояние корректное, подавляем.
        }
    }

    private List<EntityEntry> UpdateEntityTimestamps()
    {
        List<EntityEntry> softDeletedEntries = [];

        if (!ChangeTracker.HasChanges())
        {
            return softDeletedEntries;
        }

        DateTime utcNow = DateTime.UtcNow;
        foreach (EntityEntry entry in ChangeTracker.Entries().ToArray())
        {
            if (entry.Entity is ISoftDeletableEntity softDeletable && entry.State is EntityState.Deleted)
            {
                _logger.LogDebug("Обработка мягкого удаления (синхронно) для сущности {EntityType}.", entry.Entity.GetType().FullName);

                HandleSoftDelete(softDeletable, entry, softDeletedEntries);
            }

            UpdateTimestamps(entry.Entity, entry.State, utcNow);
        }

        return softDeletedEntries;
    }

    private async Task<List<EntityEntry>> UpdateEntityTimestampsAsync(CancellationToken cancellationToken)
    {
        List<EntityEntry> softDeletedEntries = [];

        if (!ChangeTracker.HasChanges())
        {
            return softDeletedEntries;
        }

        DateTime utcNow = DateTime.UtcNow;
        foreach (EntityEntry entry in ChangeTracker.Entries().ToArray())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (entry.Entity is ISoftDeletableEntity softDeletable && entry.State is EntityState.Deleted)
            {
                _logger.LogDebug("Обработка мягкого удаления (асинхронно) для сущности {EntityType}.", entry.Entity.GetType().FullName);

                await HandleSoftDeleteAsync(softDeletable, entry, softDeletedEntries, cancellationToken).ConfigureAwait(false);
            }

            UpdateTimestamps(entry.Entity, entry.State, utcNow);
        }

        return softDeletedEntries;
    }

    private void HandleSoftDelete(ISoftDeletableEntity softDeletable, EntityEntry entry, List<EntityEntry> softDeletedEntries)
    {
        HashSet<string> visited = [];

        HandleSoftDeleteInternal(softDeletable, entry, visited, softDeletedEntries);
    }

    private Task HandleSoftDeleteAsync(
        ISoftDeletableEntity softDeletable,
        EntityEntry entry,
        List<EntityEntry> softDeletedEntries,
        CancellationToken cancellationToken)
    {
        HashSet<string> visited = [];

        return HandleSoftDeleteInternalAsync(softDeletable, entry, visited, softDeletedEntries, cancellationToken);
    }

    private void HandleSoftDeleteInternal(ISoftDeletableEntity softDeletable, EntityEntry entry, HashSet<string> visited, List<EntityEntry> softDeletedEntries)
    {
        string key = GetEntryKey(entry);
        if (!visited.Add(key))
        {
            return;
        }

        entry.State = EntityState.Modified;
        softDeletable.SoftDelete();
        softDeletedEntries.Add(entry);

        foreach (NavigationEntry navigation in entry.Navigations.Where(IsDependentsNavigation))
        {
            if (!navigation.IsLoaded)
            {
                navigation.Load();
            }

            ProcessNavigationEntry(navigation, visited, softDeletedEntries);
        }
    }

    private async Task HandleSoftDeleteInternalAsync(
        ISoftDeletableEntity softDeletable,
        EntityEntry entry,
        HashSet<string> visited,
        List<EntityEntry> softDeletedEntries,
        CancellationToken cancellationToken)
    {
        string key = GetEntryKey(entry);
        if (!visited.Add(key))
        {
            return;
        }

        entry.State = EntityState.Modified;
        softDeletable.SoftDelete();
        softDeletedEntries.Add(entry);

        foreach (NavigationEntry navigation in entry.Navigations.Where(IsDependentsNavigation))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!navigation.IsLoaded)
            {
                await navigation.LoadAsync(cancellationToken).ConfigureAwait(false);
            }

            await ProcessNavigationEntryAsync(navigation, visited, softDeletedEntries, cancellationToken).ConfigureAwait(false);
        }
    }

    private void ProcessNavigationEntry(NavigationEntry navigation, HashSet<string> visited, List<EntityEntry> softDeletedEntries)
    {
        IForeignKey? foreignKey = (navigation.Metadata as INavigation)?.ForeignKey;
        if (foreignKey is null)
        {
            return;
        }

        switch (foreignKey.DeleteBehavior)
        {
            case DeleteBehavior.Cascade:
                if (navigation.CurrentValue is IEnumerable<object> collection)
                {
                    foreach (object related in collection)
                    {
                        if (related is ISoftDeletableEntity relatedSoftDeletable)
                        {
                            HandleSoftDeleteInternal(relatedSoftDeletable, Entry(relatedSoftDeletable), visited, softDeletedEntries);
                        }
                    }

                    break;
                }

                if (navigation.CurrentValue is ISoftDeletableEntity singleRelated)
                {
                    HandleSoftDeleteInternal(singleRelated, Entry(singleRelated), visited, softDeletedEntries);
                }

                break;

            case DeleteBehavior.SetNull:
                if (navigation.CurrentValue is IEnumerable<object> nullableCollection)
                {
                    foreach (object related in nullableCollection)
                    {
                        SetForeignKeyToNull(related, foreignKey);
                    }

                    break;
                }

                if (navigation.CurrentValue is object nullableRelated)
                {
                    SetForeignKeyToNull(nullableRelated, foreignKey);
                }

                break;

            case DeleteBehavior.Restrict:
                throw new NotSupportedException(
                    $"Проверка ограничения {nameof(DeleteBehavior.Restrict)} выполняется в момент удаления из DbSet.Remove, "
                    + $"поэтому мягкое удаление с поведением {nameof(DeleteBehavior.Restrict)} не поддерживается.");
        }
    }

    private async Task ProcessNavigationEntryAsync(NavigationEntry navigation, HashSet<string> visited, List<EntityEntry> softDeletedEntries, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IForeignKey? foreignKey = (navigation.Metadata as INavigation)?.ForeignKey;
        if (foreignKey is null)
        {
            return;
        }

        switch (foreignKey.DeleteBehavior)
        {
            case DeleteBehavior.Cascade:
                if (navigation.CurrentValue is IEnumerable<object> collection)
                {
                    foreach (object related in collection)
                    {
                        if (related is ISoftDeletableEntity relatedSoftDeletable)
                        {
                            await HandleSoftDeleteInternalAsync(relatedSoftDeletable, Entry(relatedSoftDeletable), visited, softDeletedEntries, cancellationToken)
                                .ConfigureAwait(false);
                        }
                    }

                    break;
                }

                if (navigation.CurrentValue is ISoftDeletableEntity singleRelated)
                {
                    await HandleSoftDeleteInternalAsync(singleRelated, Entry(singleRelated), visited, softDeletedEntries, cancellationToken).ConfigureAwait(false);
                }

                break;

            case DeleteBehavior.SetNull:
                if (navigation.CurrentValue is IEnumerable<object> nullableCollection)
                {
                    foreach (object related in nullableCollection)
                    {
                        SetForeignKeyToNull(related, foreignKey);
                    }

                    break;
                }

                if (navigation.CurrentValue is object nullableRelated)
                {
                    SetForeignKeyToNull(nullableRelated, foreignKey);
                }

                break;

            case DeleteBehavior.Restrict:
                throw new NotSupportedException(
                    $"Проверка ограничения {nameof(DeleteBehavior.Restrict)} выполняется в момент удаления из DbSet.Remove, "
                    + $"поэтому мягкое удаление с поведением {nameof(DeleteBehavior.Restrict)} не поддерживается.");
        }
    }

    /*
     * После сохранения удалённая запись отвязывается от контекста: иначе поиск по ключу вернул бы её
     * из трекера в обход глобального фильтра. Отвязывать раньше нельзя — запись не была бы сохранена.
     */
    private static void DetachSoftDeleted(List<EntityEntry> softDeletedEntries, bool acceptAllChangesOnSuccess)
    {
        if (!acceptAllChangesOnSuccess)
        {
            return;
        }

        foreach (EntityEntry entry in softDeletedEntries)
        {
            entry.State = EntityState.Detached;
        }
    }

    /*
     * Каскад идёт только от главной сущности к зависимым. Обратная навигация (например, от клейма
     * к пользователю) принадлежит тому же внешнему ключу, и её обход удалил бы владельца записи.
     */
    private static bool IsDependentsNavigation(NavigationEntry navigation)
    {
        return navigation.Metadata is INavigation { IsOnDependent: false };
    }
}
