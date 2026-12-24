using Dtoriki.Data.Core.Entities;
using Dtoriki.Data.Core.Extensions;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Сущность токена пользователя Identity с аудитом времени и мягким удалением.
/// </summary>
/// <typeparam name="TSelfToken">Тип самого токена (self-type для навигаций).</typeparam>
/// <typeparam name="TUser">Тип сущности пользователя.</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа.</typeparam>
/// <remarks>
/// Базовый тип <see cref="IdentityUserToken{TKey}"/> использует составной ключ, несовместимый с мягким удалением.
/// Сущность вводит суррогатный первичный ключ <see cref="Id"/>, а уникальность тройки
/// пользователь + провайдер + имя обеспечивается частичным уникальным индексом среди неудалённых строк.
/// </remarks>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public class IdentityUserTokenEntity<TSelfToken, TUser, TUserClaim, TRole, TRoleClaim, TLogin, TKey> :
    IdentityUserToken<TKey>,
    ISoftDeletableEntity<TKey>
    where TKey : IEquatable<TKey>
    where TUser : IdentityUserEntity<TUser, TUserClaim, TRole, TRoleClaim, TLogin, TSelfToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUser, TUserClaim, TLogin, TSelfToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUser, TRole, TRoleClaim, TLogin, TSelfToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUser, TUserClaim, TRole, TRoleClaim, TSelfToken, TKey>
    where TSelfToken : IdentityUserTokenEntity<TSelfToken, TUser, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUser, TUserClaim, TLogin, TSelfToken, TKey>
{
    private TKey _id = default!;

    private long _lastUpdatedAtTicks;
    private DateTime _createdAtUtc;

    internal bool _infrastructureFlushed;
    internal int _infrastructureFlushStarted;

    internal DateTime? _createdAtUtcInfrastructure;
    internal DateTime? _lastUpdatedAtInfrastructure;

    internal DateTime? _deletedAtUtc;
    internal DateTime? _recoveredAtUtc;
    internal bool? _isDeletedInfrastructure;
    internal int _deletedState;

    /// <summary>
    /// Возвращает или задаёт суррогатный уникальный идентификатор токена.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается при попытке установить значение по умолчанию для типа <typeparamref name="TKey"/>.</exception>
    public TKey Id
    {
        get => _id;
        set
        {
            if (EqualityComparer<TKey>.Default.Equals(value, default!))
            {
                throw new ArgumentException($"{nameof(Id)} не может быть значением по умолчанию.", nameof(Id));
            }

            if (EqualityComparer<TKey>.Default.Equals(_id, value))
            {
                return;
            }

            _id = value;
        }
    }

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
    /// Возвращает или задаёт пользователя, которому принадлежит токен.
    /// </summary>
    public TUser? User { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр сущности токена пользователя.
    /// </summary>
    public IdentityUserTokenEntity()
    {
        _createdAtUtc = DateTime.SpecifyKind(default, DateTimeKind.Utc);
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
