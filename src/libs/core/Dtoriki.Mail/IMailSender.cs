namespace Dtoriki.Mail;

/// <summary>
/// Определяет контракт немедленной отправки письма.
/// </summary>
public interface IMailSender
{
    /// <summary>
    /// Отправляет письмо и завершается, когда сервер его принял.
    /// </summary>
    /// <param name="letter">Письмо.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после отправки.</returns>
    Task SendAsync(MailLetter letter, CancellationToken cancellationToken = default);
}
