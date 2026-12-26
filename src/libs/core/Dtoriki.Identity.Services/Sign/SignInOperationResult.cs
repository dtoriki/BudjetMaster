namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Представляет результат операции входа пользователя.
/// </summary>
/// <typeparam name="TKey">Тип идентификатора пользователя.</typeparam>
/// <remarks>
/// Экземпляры создаются только фабричными методами <see cref="Success"/> и <see cref="Fail(SignInStatus, string)"/>,
/// что удерживает инвариант: успешный результат содержит идентификатор и имя пользователя,
/// неуспешный — причину отказа.
/// </remarks>
/// <exception cref="ArgumentException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class SignInOperationResult<TKey>
    where TKey : IEquatable<TKey>
{
    private readonly TKey? _userId;
    private readonly string? _userName;
    private readonly Func<string> _readReason;

    /// <summary>
    /// Возвращает статус операции входа.
    /// </summary>
    public SignInStatus Status { get; }

    /// <summary>
    /// Возвращает <see langword="true"/>, если вход выполнен успешно; иначе <see langword="false"/>.
    /// </summary>
    public bool IsSuccess => Status == SignInStatus.Success;

    /// <summary>
    /// Возвращает описание причины отказа. Для успешного результата — пустая строка.
    /// </summary>
    public string Reason => _readReason();

    /// <summary>
    /// Возвращает признак сохранения сессии между запусками браузера.
    /// </summary>
    public bool RememberMe { get; }

    /// <summary>
    /// Возвращает дату и время (UTC) выдачи результата.
    /// </summary>
    public DateTime IssuedAtUtc { get; }

    /// <summary>
    /// Возвращает идентификатор вошедшего пользователя.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при обращении для неуспешного результата.</exception>
    public TKey UserId
    {
        get
        {
            if (!IsSuccess || _userId is null)
            {
                throw new InvalidOperationException($"Обращение к {nameof(UserId)} недопустимо для неуспешного результата: {Reason}");
            }

            return _userId;
        }
    }

    /// <summary>
    /// Возвращает имя вошедшего пользователя.
    /// </summary>
    /// <exception cref="InvalidOperationException">Выбрасывается при обращении для неуспешного результата.</exception>
    public string UserName
    {
        get
        {
            if (!IsSuccess || _userName is null)
            {
                throw new InvalidOperationException($"Обращение к {nameof(UserName)} недопустимо для неуспешного результата: {Reason}");
            }

            return _userName;
        }
    }

    private SignInOperationResult(
        SignInStatus status,
        TKey? userId,
        string? userName,
        Func<string> readReason,
        bool rememberMe,
        DateTime issuedAtUtc)
    {
        Status = status;
        _userId = userId;
        _userName = userName;
        _readReason = readReason;
        RememberMe = rememberMe;
        IssuedAtUtc = issuedAtUtc;
    }

    /// <summary>
    /// Создаёт успешный результат входа.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="userName">Имя пользователя.</param>
    /// <param name="rememberMe">Признак сохранения сессии между запусками браузера.</param>
    /// <returns>Успешный результат операции входа.</returns>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="userName"/> пусто или состоит из пробелов.</exception>
    public static SignInOperationResult<TKey> Success(TKey userId, string userName, bool rememberMe)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        return new SignInOperationResult<TKey>(
            SignInStatus.Success,
            userId,
            userName,
            readReason: () => string.Empty,
            rememberMe,
            DateTime.UtcNow);
    }

    /// <summary>
    /// Создаёт неуспешный результат входа.
    /// </summary>
    /// <param name="status">Статус, объясняющий причину отказа.</param>
    /// <param name="reason">Описание причины отказа.</param>
    /// <returns>Неуспешный результат операции входа.</returns>
    /// <exception cref="ArgumentException">Выбрасывается, если <paramref name="status"/> равен <see cref="SignInStatus.Success"/> либо <paramref name="reason"/> пусто.</exception>
    public static SignInOperationResult<TKey> Fail(SignInStatus status, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        return Fail(status, () => reason);
    }

    // Причина читается при каждом обращении, поэтому показанная ошибка меняется вместе с языком страницы.
    internal static SignInOperationResult<TKey> Fail(SignInStatus status, Func<string> readReason)
    {
        ArgumentNullException.ThrowIfNull(readReason);

        if (status == SignInStatus.Success)
        {
            throw new ArgumentException($"Неуспешный результат не может иметь статус {nameof(SignInStatus.Success)}.", nameof(status));
        }

        return new SignInOperationResult<TKey>(
            status,
            userId: default,
            userName: null,
            readReason,
            rememberMe: false,
            DateTime.UtcNow);
    }
}
