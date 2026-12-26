using System.Net;
using Dtoriki.Identity.Services.Results;

namespace Dtoriki.Identity.Services.Accounts;

/// <summary>
/// Определяет контракт восстановления забытого пароля ссылкой из письма.
/// </summary>
public interface IPasswordRecoveryService
{
    /// <summary>
    /// Ставит в очередь письмо со ссылкой, если адрес принадлежит действующему пользователю и подтверждён.
    /// </summary>
    /// <param name="email">Адрес электронной почты.</param>
    /// <param name="clientAddress">Сетевой адрес клиента, по которому считаются запросы. Значение <see langword="null"/> означает, что адрес неизвестен: такие запросы считаются вместе.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns><see langword="false"/>, если исчерпан лимит запросов сетевого адреса; иначе <see langword="true"/> независимо от того, отправлено ли письмо.</returns>
    Task<bool> RequestAsync(string email, IPAddress? clientAddress, CancellationToken cancellationToken = default);

    /// <summary>
    /// Задаёт новый пароль, если код из ссылки действителен.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="code">Код из ссылки.</param>
    /// <param name="newPassword">Новый пароль в открытом виде.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат операции с именем пользователя либо перечнем причин отказа.</returns>
    Task<OperationResult<string>> ResetAsync(Guid userId, string code, string newPassword, CancellationToken cancellationToken = default);
}
