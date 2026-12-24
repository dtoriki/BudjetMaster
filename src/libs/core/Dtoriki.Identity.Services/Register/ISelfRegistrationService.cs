using System.Net;
using Dtoriki.Identity.Services.Results;

namespace Dtoriki.Identity.Services.Register;

/// <summary>
/// Определяет контракт самостоятельной регистрации пользователя, который ещё не вошёл в систему.
/// </summary>
public interface ISelfRegistrationService
{
    /// <summary>
    /// Регистрирует пользователя без ролей и выдаёт одноразовый токен входа.
    /// </summary>
    /// <param name="userName">Имя пользователя.</param>
    /// <param name="email">Адрес электронной почты.</param>
    /// <param name="password">Пароль в открытом виде.</param>
    /// <param name="clientAddress">Сетевой адрес клиента, по которому считаются попытки. Значение <see langword="null"/> означает, что адрес неизвестен: такие попытки считаются вместе.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат операции с одноразовым токеном входа либо перечнем причин отказа.</returns>
    Task<OperationResult<string>> RegisterAsync(
        string userName,
        string email,
        string password,
        IPAddress? clientAddress,
        CancellationToken cancellationToken = default);
}
