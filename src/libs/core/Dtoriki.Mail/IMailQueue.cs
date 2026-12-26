namespace Dtoriki.Mail;

/// <summary>
/// Определяет контракт очереди писем, которые отправляются в фоне.
/// </summary>
public interface IMailQueue
{
    /// <summary>
    /// Ставит письмо в очередь, не дожидаясь отправки.
    /// </summary>
    /// <param name="letter">Письмо.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся, когда письмо принято в очередь.</returns>
    Task EnqueueAsync(MailLetter letter, CancellationToken cancellationToken = default);
}
