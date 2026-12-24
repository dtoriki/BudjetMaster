using Dtoriki.Data.Core.Entities;
using Dtoriki.Data.Core.Extensions;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Реализация сущности роли Identity с аудитом времени создания и обновления и мягким удалением.
/// </summary>
/// <typeparam name="TRoleSelf">Тип самой сущности роли (self-type для навигаций).</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа.</typeparam>
/// <remarks>
/// Инварианты мягкого удаления совпадают с инвариантами сущности пользователя:
/// метки <see cref="DeletedAtUtc"/> и <see cref="RecoveredAtUtc"/> взаимоисключающи,
/// переходы состояния идемпотентны и выполняются lock-free операциями.
/// </remarks>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityRoleEntity<TRoleSelf, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey> :
    IdentityRole<TKey>,
    IEntity<TKey>,
    ISoftDeletableEntity<TKey>
    where TKey : IEquatable<TKey>
    where TRoleSelf : IdentityRoleEntity<TRoleSelf, TRoleClaim, TUser, TUserClaim, TLogin, TToken, TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRoleSelf, TRoleClaim, TLogin, TToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRoleSelf, TRoleClaim, TLogin, TToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUser, TUserClaim, TRoleSelf, TRoleClaim, TToken, TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUser, TUserClaim, TRoleSelf, TRoleClaim, TLogin, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRoleSelf, TUser, TUserClaim, TLogin, TToken, TKey>
{
    private const int MAX_ROLE_NAME_LENGTH = 256;

    private long _lastUpdatedAtTicks;
    private DateTime _createdAtUtc;

    private string? _name;
    private string? _normalizedName;
    private string? _concurrencyStamp = Guid.NewGuid().ToString();

    internal bool _infrastructureFlushed;
    internal int _infrastructureFlushStarted;

    internal DateTime? _createdAtUtcInfrastructure;
    internal DateTime? _lastUpdatedAtInfrastructure;

    internal DateTime? _deletedAtUtc;
    internal DateTime? _recoveredAtUtc;
    internal bool? _isDeletedInfrastructure;
    internal int _deletedState;

    /// <summary>
    /// Возвращает или задаёт дату и время (UTC) создания сущности.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение не в формате <see cref="DateTimeKind.Utc"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение позже <see cref="LastUpdatedAtUtc"/>.</exception>
    public DateTime CreatedAtUtc
    {
        get
        {
            FlushInfrastructure();

            return _createdAtUtc;
        }

        set => SetCreated(value);
    }

    /// <summary>
    /// Возвращает или задаёт дату и время (UTC) последнего изменения сущности.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение не в формате <see cref="DateTimeKind.Utc"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение раньше <see cref="CreatedAtUtc"/>.</exception>
    public DateTime LastUpdatedAtUtc
    {
        get
        {
            FlushInfrastructure();

            return new DateTime(Interlocked.Read(ref _lastUpdatedAtTicks), DateTimeKind.Utc);
        }

        set
        {
            FlushInfrastructure();

            if (value.Ticks == Interlocked.Read(ref _lastUpdatedAtTicks))
            {
                return;
            }

            _ = this.SetLastUpdatedAtUtcSafe(ref _lastUpdatedAtTicks, _createdAtUtc, value);
        }
    }

    /// <summary>
    /// Возвращает или задаёт признак мягкого удаления.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при нарушении инфраструктурного инварианта мягкого удаления.</exception>
    public bool IsDeleted
    {
        get
        {
            FlushInfrastructure();

            return Volatile.Read(ref _deletedState) == 1;
        }

        set
        {
            FlushInfrastructure();

            bool currentlyDeleted = Volatile.Read(ref _deletedState) == 1;
            if (currentlyDeleted == value)
            {
                return;
            }

            if (value)
            {
                SoftDelete();

                return;
            }

            Recover();
        }
    }

    /// <summary>
    /// Возвращает дату и время (UTC) мягкого удаления сущности либо <see langword="null"/>, если сущность активна.
    /// </summary>
    public DateTime? DeletedAtUtc => _deletedAtUtc;

    /// <summary>
    /// Возвращает дату и время (UTC) восстановления сущности либо <see langword="null"/>, если сущность не восстанавливалась.
    /// </summary>
    public DateTime? RecoveredAtUtc => _recoveredAtUtc;

    /// <summary>
    /// Возвращает или задаёт имя роли.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение пустое или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение превышает 256 символов.</exception>
    public override string? Name
    {
        get => _name;
        set
        {
            if (value is not null)
            {
                IdentityEntityValidation.ThrowIfWhiteSpace(value);
                IdentityEntityValidation.ThrowIfTooLong(value, MAX_ROLE_NAME_LENGTH);
            }

            if (value == _name)
            {
                return;
            }

            _name = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт нормализованное имя роли.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение пустое или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение превышает 256 символов.</exception>
    public override string? NormalizedName
    {
        get => _normalizedName;
        set
        {
            if (value is not null)
            {
                IdentityEntityValidation.ThrowIfWhiteSpace(value);
                IdentityEntityValidation.ThrowIfTooLong(value, MAX_ROLE_NAME_LENGTH);
            }

            if (value == _normalizedName)
            {
                return;
            }

            _normalizedName = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт метку параллелизма роли.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение является пустой строкой.</exception>
    public override string? ConcurrencyStamp
    {
        get => _concurrencyStamp;
        set
        {
            IdentityEntityValidation.ThrowIfEmptyString(value);

            if (_concurrencyStamp == value)
            {
                return;
            }

            _concurrencyStamp = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт коллекцию пользователей, которым назначена роль.
    /// </summary>
    public ICollection<TUser> Users { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт коллекцию клеймов роли.
    /// </summary>
    public ICollection<TRoleClaim> Claims { get; set; } = [];

    /// <summary>
    /// Инициализирует новый экземпляр сущности роли.
    /// </summary>
    public IdentityRoleEntity()
    {
        _createdAtUtc = DateTime.SpecifyKind(default, DateTimeKind.Utc);
    }

    /// <summary>
    /// Инициализирует новый экземпляр сущности роли с указанным именем.
    /// </summary>
    /// <param name="roleName">Имя роли.</param>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="roleName"/> пустой или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="roleName"/> превышает 256 символов.</exception>
    public IdentityRoleEntity(string roleName)
        : base(roleName)
    {
        IdentityEntityValidation.ThrowIfWhiteSpace(roleName, nameof(roleName));
        IdentityEntityValidation.ThrowIfTooLong(roleName, MAX_ROLE_NAME_LENGTH, nameof(roleName));

        _createdAtUtc = DateTime.SpecifyKind(default, DateTimeKind.Utc);
        _name = roleName;
        _normalizedName = roleName.ToUpperInvariant();
    }

    /// <summary>
    /// Устанавливает метку последнего изменения без гарантии монотонности.
    /// </summary>
    /// <param name="value">Новое значение метки в формате UTC.</param>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="value"/> не в формате UTC.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="value"/> раньше <see cref="CreatedAtUtc"/>.</exception>
    public void SetLastUpdatedAtUtcUnsafe(DateTime value)
    {
        FlushInfrastructure();

        _ = this.SetLastUpdatedAtUtcUnsafe(ref _lastUpdatedAtTicks, _createdAtUtc, value);
    }

    /// <summary>
    /// Идемпотентно помечает сущность как мягко удалённую.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при нарушении инварианта мягкого удаления.</exception>
    public virtual void SoftDelete()
    {
        FlushInfrastructure();

        _ = this.SoftDeleteSafe(ref _deletedState, ref _deletedAtUtc, ref _recoveredAtUtc, Touch);
    }

    /// <summary>
    /// Идемпотентно восстанавливает мягко удалённую сущность.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при нарушении инварианта мягкого удаления.</exception>
    public virtual void Recover()
    {
        FlushInfrastructure();

        _ = this.RecoverSafe(ref _deletedState, ref _deletedAtUtc, ref _recoveredAtUtc, Touch);
    }

    /// <summary>
    /// Обновляет <see cref="LastUpdatedAtUtc"/> до текущего момента UTC.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при превышении числа попыток атомарного обновления метки.</exception>
    public virtual void Touch()
    {
        FlushInfrastructure();

        _ = this.TouchSafe(ref _lastUpdatedAtTicks, _createdAtUtc);
    }

    /// <summary>
    /// Устанавливает дату и время (UTC) создания сущности.
    /// </summary>
    /// <param name="dateTime">Дата и время создания в формате UTC.</param>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="dateTime"/> не в формате UTC.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="dateTime"/> позже <see cref="LastUpdatedAtUtc"/>.</exception>
    public void SetCreated(DateTime dateTime)
    {
        if (_createdAtUtc.Ticks == dateTime.Ticks)
        {
            return;
        }

        FlushInfrastructure();

        _ = this.SetCreatedAtUtcSafe(ref _createdAtUtc, ref _lastUpdatedAtTicks, dateTime);
    }

    /// <summary>
    /// Выполняет ленивый перенос инфраструктурных значений, загруженных ORM, в рабочие поля сущности.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при нарушении инварианта мягкого удаления после переноса.</exception>
    protected virtual void FlushInfrastructure()
    {
        if (Volatile.Read(ref _infrastructureFlushed))
        {
            return;
        }

        _ = this.FlushInfrastructureTimestampsSafe(
            ref _infrastructureFlushStarted,
            ref _createdAtUtcInfrastructure,
            ref _createdAtUtc,
            ref _lastUpdatedAtInfrastructure,
            ref _lastUpdatedAtTicks,
            ref _infrastructureFlushed);

        _ = this.FlushInfrastructureIsDeleted(ref _isDeletedInfrastructure, ref _deletedState);

        if (_deletedAtUtc.HasValue && _recoveredAtUtc.HasValue)
        {
            throw new InvalidOperationException(
                $"Нарушен инвариант мягкого удаления: одновременно заданы {nameof(DeletedAtUtc)} и {nameof(RecoveredAtUtc)}.");
        }

        if (Volatile.Read(ref _deletedState) == 1 && !_deletedAtUtc.HasValue)
        {
            throw new InvalidOperationException($"Нарушен инвариант: {nameof(IsDeleted)} == true без {nameof(DeletedAtUtc)}.");
        }
    }
}
