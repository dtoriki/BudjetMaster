using Dtoriki.Data.Core.Entities;
using Dtoriki.Data.Core.Extensions;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Data.Entities;

/// <summary>
/// Реализация сущности пользователя Identity с аудитом времени создания и обновления,
/// мягким удалением и расширенной валидацией доменных значений.
/// </summary>
/// <typeparam name="TUserSelf">Тип самой сущности пользователя (self-type для навигаций).</typeparam>
/// <typeparam name="TUserClaim">Тип сущности пользовательского клейма.</typeparam>
/// <typeparam name="TRole">Тип сущности роли.</typeparam>
/// <typeparam name="TRoleClaim">Тип сущности клейма роли.</typeparam>
/// <typeparam name="TLogin">Тип сущности внешнего логина.</typeparam>
/// <typeparam name="TToken">Тип сущности токена пользователя.</typeparam>
/// <typeparam name="TKey">Тип первичного ключа.</typeparam>
/// <remarks>
/// Инварианты мягкого удаления:
/// <list type="bullet">
///   <item><description>Если <see cref="IsDeleted"/> == <see langword="true"/>, то <see cref="DeletedAtUtc"/> имеет значение, а <see cref="RecoveredAtUtc"/> == <see langword="null"/>.</description></item>
///   <item><description>Если <see cref="IsDeleted"/> == <see langword="false"/> и сущность ранее удалялась, то <see cref="RecoveredAtUtc"/> имеет значение, а <see cref="DeletedAtUtc"/> == <see langword="null"/>.</description></item>
///   <item><description>Одновременное ненулевое значение <see cref="DeletedAtUtc"/> и <see cref="RecoveredAtUtc"/> исключено.</description></item>
/// </list>
/// Переходы состояния удаления выполняются lock-free операциями и идемпотентны при конкурентных вызовах.
/// </remarks>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
/// <exception cref="FormatException"/>
public class IdentityUserEntity<TUserSelf, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey> :
    IdentityUser<TKey>,
    IEntity<TKey>,
    ISoftDeletableEntity<TKey>
    where TKey : IEquatable<TKey>
    where TUserSelf : IdentityUserEntity<TUserSelf, TUserClaim, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TRole : IdentityRoleEntity<TRole, TRoleClaim, TUserSelf, TUserClaim, TLogin, TToken, TKey>
    where TUserClaim : IdentityUserClaimEntity<TUserClaim, TUserSelf, TRole, TRoleClaim, TLogin, TToken, TKey>
    where TLogin : IdentityUserLoginEntity<TLogin, TUserSelf, TUserClaim, TRole, TRoleClaim, TToken, TKey>
    where TToken : IdentityUserTokenEntity<TToken, TUserSelf, TUserClaim, TRole, TRoleClaim, TLogin, TKey>
    where TRoleClaim : IdentityRoleClaimEntity<TRoleClaim, TRole, TUserSelf, TUserClaim, TLogin, TToken, TKey>
{
    private const int MAX_USER_NAME_LENGTH = 256;

    private long _lastUpdatedAtTicks;
    private DateTime _createdAtUtc;

    private string? _userName;
    private string? _normalizedUserName;
    private string? _email;
    private string? _normalizedEmail;
    private string? _passwordHash;
    private string? _securityStamp;
    private string? _concurrencyStamp = Guid.NewGuid().ToString();
    private string? _phoneNumber;

    private bool _phoneNumberConfirmed;
    private bool _twoFactorEnabled;
    private bool _lockoutEnabled;

    private int _accessFailedCount;

    private DateTimeOffset? _lockoutEnd;

    internal bool _infrastructureFlushed;
    internal int _infrastructureFlushStarted; // 0 – не начато, 1 – выполняется/завершено

    internal DateTime? _createdAtUtcInfrastructure;
    internal DateTime? _lastUpdatedAtInfrastructure;

    internal DateTime? _deletedAtUtc;
    internal DateTime? _recoveredAtUtc;
    internal bool? _isDeletedInfrastructure;
    internal int _deletedState; // 0 = активна, 1 = удалена, 2 = переход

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
    /// Возвращает или задаёт дату и время (UTC) последнего изменения сущности (монотонно неубывающее).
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
    /// <remarks>
    /// Установка <see langword="true"/> вызывает <see cref="SoftDelete"/>, <see langword="false"/> — <see cref="Recover"/>.
    /// Повторная установка того же значения идемпотентна.
    /// </remarks>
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
            /*
             * Ленивый перенос инфраструктурных полей выполняется до вычисления текущего состояния:
             * иначе ранний выход по идемпотентности пропустит перенос и оставит рассинхронизацию.
             */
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
    /*
     * Публичный сеттер отсутствует: значение устанавливается только через SoftDelete/Recover либо переносом
     * инфраструктурного значения в FlushInfrastructure. Это исключает гонки между прямым присваиванием
     * и конкурентным переходом состояния.
     */
    public DateTime? DeletedAtUtc => _deletedAtUtc;

    /// <summary>
    /// Возвращает дату и время (UTC) восстановления сущности либо <see langword="null"/>, если сущность не восстанавливалась.
    /// </summary>
    public DateTime? RecoveredAtUtc => _recoveredAtUtc;

    /// <summary>
    /// Возвращает или задаёт имя пользователя.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение пустое или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение превышает 256 символов.</exception>
    public override string? UserName
    {
        get => _userName;
        set
        {
            if (value is not null)
            {
                IdentityEntityValidation.ThrowIfWhiteSpace(value);
                IdentityEntityValidation.ThrowIfTooLong(value, MAX_USER_NAME_LENGTH);
            }

            if (value == _userName)
            {
                return;
            }

            _userName = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт нормализованное имя пользователя.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение пустое или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение превышает 256 символов.</exception>
    public override string? NormalizedUserName
    {
        get => _normalizedUserName;
        set
        {
            if (value is not null)
            {
                IdentityEntityValidation.ThrowIfWhiteSpace(value);
                IdentityEntityValidation.ThrowIfTooLong(value, MAX_USER_NAME_LENGTH);
            }

            if (value == _normalizedUserName)
            {
                return;
            }

            _normalizedUserName = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт адрес электронной почты пользователя.
    /// При успешной установке значение нормализуется и сохраняется в <see cref="NormalizedEmail"/>.
    /// </summary>
    /// <remarks>
    /// Повторная установка эквивалентного адреса (отличающегося регистром или окружающими пробелами)
    /// не изменяет состояние сущности. Установка <see langword="null"/> очищает <see cref="NormalizedEmail"/>.
    /// </remarks>
    /// <exception cref="ArgumentException">Выбрасывается, если значение пустое или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение превышает 256 символов.</exception>
    /// <exception cref="FormatException">Выбрасывается, если формат адреса некорректен.</exception>
    public override string? Email
    {
        get => _email;
        set
        {
            if (value is null)
            {
                _email = null;
                _normalizedEmail = null;

                return;
            }

            string normalized = IdentityEntityValidation.NormalizeEmail(value);

            if (ReferenceEquals(_email, value) || IdentityEntityValidation.AreEmailsEquivalent(_email, value))
            {
                return;
            }

            _email = value;
            _normalizedEmail = normalized;
        }
    }

    /// <summary>
    /// Возвращает или задаёт нормализованный адрес электронной почты.
    /// Значение должно быть эквивалентно текущему <see cref="Email"/>.
    /// </summary>
    /// <remarks>
    /// Если <see cref="Email"/> был очищен в <see langword="null"/>, любая попытка установить нормализованную форму
    /// до повторного задания <see cref="Email"/> приводит к исключению. Это исключает «оторванную» нормализованную форму.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Выбрасывается при попытке установить значение до задания <see cref="Email"/>.</exception>
    /// <exception cref="ArgumentException">Выбрасывается, если значение не соответствует текущему <see cref="Email"/>.</exception>
    /// <exception cref="FormatException">Выбрасывается, если формат нормализованной формы некорректен.</exception>
    public override string? NormalizedEmail
    {
        get => _normalizedEmail;
        set
        {
            if (value is null)
            {
                _normalizedEmail = null;

                return;
            }

            if (string.IsNullOrWhiteSpace(_email))
            {
                throw new InvalidOperationException(
                    $"Нельзя установить {nameof(NormalizedEmail)}, пока {nameof(Email)} не установлено в непустое значение.");
            }

            if (!IdentityEntityValidation.AreEmailsEquivalent(value, _email))
            {
                throw new ArgumentException("Нормализованный email не соответствует email.", nameof(NormalizedEmail));
            }

            string normalized = IdentityEntityValidation.NormalizeEmail(value);
            if (_normalizedEmail == normalized)
            {
                return;
            }

            _normalizedEmail = normalized;
        }
    }

    /// <summary>
    /// Возвращает или задаёт признак подтверждения адреса электронной почты.
    /// </summary>
    public override bool EmailConfirmed
    {
        get => base.EmailConfirmed;
        set
        {
            if (base.EmailConfirmed == value)
            {
                return;
            }

            base.EmailConfirmed = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт хэш пароля пользователя.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение является пустой строкой.</exception>
    public override string? PasswordHash
    {
        get => _passwordHash;
        set
        {
            IdentityEntityValidation.ThrowIfEmptyString(value);

            if (_passwordHash == value)
            {
                return;
            }

            _passwordHash = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт метку безопасности пользователя.
    /// </summary>
    /// <exception cref="ArgumentException">Выбрасывается, если значение является пустой строкой.</exception>
    public override string? SecurityStamp
    {
        get => _securityStamp;
        set
        {
            IdentityEntityValidation.ThrowIfEmptyString(value);

            if (_securityStamp == value)
            {
                return;
            }

            _securityStamp = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт метку параллелизма пользователя.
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
    /// Возвращает или задаёт номер телефона пользователя в исходном (неочищенном) представлении.
    /// </summary>
    /// <remarks>
    /// Требования: 10–15 значащих цифр, длина строки не более 32 символов, допустимые форматирующие символы
    /// (пробел, дефис, круглые скобки), символ <c>'+'</c> только в первой позиции.
    /// </remarks>
    /// <exception cref="ArgumentException">Выбрасывается, если значение пустое или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение превышает 32 символа.</exception>
    /// <exception cref="FormatException">Выбрасывается, если структура номера некорректна.</exception>
    public override string? PhoneNumber
    {
        get => _phoneNumber;
        set
        {
            if (value is not null)
            {
                IdentityEntityValidation.ValidatePhone(value);
            }

            if (ReferenceEquals(_phoneNumber, value) || IdentityEntityValidation.ArePhonesEquivalent(_phoneNumber, value))
            {
                return;
            }

            _phoneNumber = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт признак подтверждения номера телефона.
    /// </summary>
    public override bool PhoneNumberConfirmed
    {
        get => _phoneNumberConfirmed;
        set
        {
            if (_phoneNumberConfirmed == value)
            {
                return;
            }

            _phoneNumberConfirmed = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт признак включения двухфакторной аутентификации.
    /// </summary>
    public override bool TwoFactorEnabled
    {
        get => _twoFactorEnabled;
        set
        {
            if (_twoFactorEnabled == value)
            {
                return;
            }

            _twoFactorEnabled = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт момент окончания блокировки пользователя.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение более чем на 10 лет раньше текущего момента.</exception>
    /// <exception cref="ArgumentException">Выбрасывается, если смещение значения отлично от нуля (не UTC).</exception>
    public override DateTimeOffset? LockoutEnd
    {
        get => _lockoutEnd;
        set
        {
            if (value.HasValue && value.Value < DateTimeOffset.UtcNow.AddYears(-10))
            {
                throw new ArgumentOutOfRangeException(nameof(LockoutEnd), $"{nameof(LockoutEnd)} имеет недопустимо далёкое прошлое значение.");
            }

            if (value.HasValue && value.Value.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException($"{nameof(LockoutEnd)} должно быть в UTC (Offset=0).", nameof(LockoutEnd));
            }

            if (_lockoutEnd == value)
            {
                return;
            }

            _lockoutEnd = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт признак поддержки блокировки пользователя.
    /// </summary>
    public override bool LockoutEnabled
    {
        get => _lockoutEnabled;
        set
        {
            if (_lockoutEnabled == value)
            {
                return;
            }

            _lockoutEnabled = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт количество неудачных попыток входа.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если значение отрицательное.</exception>
    public override int AccessFailedCount
    {
        get => _accessFailedCount;
        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(AccessFailedCount), $"{nameof(AccessFailedCount)} не может быть отрицательным.");
            }

            if (_accessFailedCount == value)
            {
                return;
            }

            _accessFailedCount = value;
        }
    }

    /// <summary>
    /// Возвращает или задаёт коллекцию ролей пользователя.
    /// </summary>
    public ICollection<TRole> Roles { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт коллекцию клеймов пользователя.
    /// </summary>
    public ICollection<TUserClaim> Claims { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт коллекцию внешних логинов пользователя.
    /// </summary>
    public ICollection<TLogin> Logins { get; set; } = [];

    /// <summary>
    /// Возвращает или задаёт коллекцию токенов пользователя.
    /// </summary>
    public ICollection<TToken> Tokens { get; set; } = [];

    /// <summary>
    /// Инициализирует новый экземпляр сущности пользователя.
    /// </summary>
    public IdentityUserEntity()
    {
        _createdAtUtc = DateTime.SpecifyKind(default, DateTimeKind.Utc);
    }

    /// <summary>
    /// Инициализирует новый экземпляр сущности пользователя с указанным именем.
    /// </summary>
    /// <param name="userName">Имя пользователя.</param>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="userName"/> пустой или состоит из пробелов.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Выбрасывается, если <paramref name="userName"/> превышает 256 символов.</exception>
    public IdentityUserEntity(string userName)
        : base(userName)
    {
        IdentityEntityValidation.ThrowIfWhiteSpace(userName, nameof(userName));
        IdentityEntityValidation.ThrowIfTooLong(userName, MAX_USER_NAME_LENGTH, nameof(userName));

        _createdAtUtc = DateTime.SpecifyKind(default, DateTimeKind.Utc);
        _userName = userName;
        _normalizedUserName = userName.ToUpperInvariant();
    }

    /// <summary>
    /// Устанавливает метку последнего изменения без гарантии монотонности.
    /// </summary>
    /// <remarks>
    /// Допускает понижение значения до величины, не меньшей <see cref="CreatedAtUtc"/>, не потокобезопасен
    /// и не вызывает <see cref="Touch"/>. Предназначен исключительно для инфраструктурных сценариев
    /// (импорт, миграции, воспроизведение истории).
    /// </remarks>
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
    /// <remarks>
    /// Устанавливает <see cref="IsDeleted"/> в <see langword="true"/>, фиксирует <see cref="DeletedAtUtc"/>
    /// и очищает <see cref="RecoveredAtUtc"/>. Потокобезопасно.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Выбрасывается при нарушении инварианта мягкого удаления.</exception>
    public virtual void SoftDelete()
    {
        FlushInfrastructure();

        _ = this.SoftDeleteSafe(ref _deletedState, ref _deletedAtUtc, ref _recoveredAtUtc, Touch);
    }

    /// <summary>
    /// Идемпотентно восстанавливает мягко удалённую сущность.
    /// </summary>
    /// <remarks>
    /// Устанавливает <see cref="IsDeleted"/> в <see langword="false"/>, фиксирует <see cref="RecoveredAtUtc"/>
    /// и очищает <see cref="DeletedAtUtc"/>. Потокобезопасно.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Выбрасывается при нарушении инварианта мягкого удаления.</exception>
    public virtual void Recover()
    {
        FlushInfrastructure();

        _ = this.RecoverSafe(ref _deletedState, ref _deletedAtUtc, ref _recoveredAtUtc, Touch);
    }

    /// <summary>
    /// Обновляет <see cref="LastUpdatedAtUtc"/> до текущего момента UTC (монотонно, потокобезопасно).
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
    /// <remarks>
    /// Идемпотентен и потокобезопасен: повторные вызовы после успешного переноса выполняются как no-op.
    /// Вызывается автоматически геттерами временных меток и признака удаления.
    /// </remarks>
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
