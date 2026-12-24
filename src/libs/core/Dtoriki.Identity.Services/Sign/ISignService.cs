namespace Dtoriki.Identity.Services.Sign;

/// <summary>
/// Определяет контракт проверки учётных данных и выдачи одноразового токена входа.
/// </summary>
public interface ISignService
{
    /// <summary>
    /// Проверяет учётные данные без выдачи аутентификационной куки.
    /// </summary>
    /// <param name="userName">Имя пользователя или адрес электронной почты.</param>
    /// <param name="password">Пароль в открытом виде.</param>
    /// <param name="rememberMe">Признак сохранения сессии между запусками браузера.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат проверки учётных данных.</returns>
    Task<SignInOperationResult<Guid>> ValidateCredentialsAsync(
        string userName,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет учётные данные и, при успехе, выдаёт одноразовый токен входа.
    /// </summary>
    /// <param name="userName">Имя пользователя или адрес электронной почты.</param>
    /// <param name="password">Пароль в открытом виде.</param>
    /// <param name="rememberMe">Признак сохранения сессии между запусками браузера.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Кортеж результата проверки и токена. Токен равен <see langword="null"/> при неуспешной проверке.</returns>
    Task<(SignInOperationResult<Guid> Result, string? Token)> IssueSignInTokenAsync(
        string userName,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken = default);
}
