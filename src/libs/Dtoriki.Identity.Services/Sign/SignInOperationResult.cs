namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Представляет результат операции входа пользователя.
/// </summary>
/// <typeparam name="TKey">Тип идентификатора пользователя.</typeparam>
/// <remarks>
/// Экземпляры создаются только фабричными методами <see cref="Success"/> и <see cref="Fail"/>,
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
    public string Reason { get; }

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
        string reason,
        bool rememberMe,
        DateTime issuedAtUtc)
    {
        Status = status;
        _userId = userId;
        _userName = userName;
        Reason = reason;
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
            reason: string.Empty,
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

        if (status == SignInStatus.Success)
        {
            throw new ArgumentException($"Неуспешный результат не может иметь статус {nameof(SignInStatus.Success)}.", nameof(status));
        }

        return new SignInOperationResult<TKey>(
            status,
            userId: default,
            userName: null,
            reason,
            rememberMe: false,
            DateTime.UtcNow);
    }
}
