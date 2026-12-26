namespace Dtoriki.Identity.Services.Accounts;

/// <summary>
/// Определяет контракт подтверждения адреса электронной почты ссылкой из письма.
/// </summary>
public interface IEmailConfirmationService
{
    /// <summary>
    /// Ставит в очередь письмо со ссылкой на текущий адрес пользователя.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Итог запроса письма.</returns>
    Task<ConfirmationLetterStatus> SendAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отмечает адрес пользователя подтверждённым, если код из ссылки действителен.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="code">Код из ссылки.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns><see langword="true"/>, если адрес подтверждён; <see langword="false"/>, если ссылка недействительна.</returns>
    Task<bool> ConfirmAsync(Guid userId, string code, CancellationToken cancellationToken = default);
}
