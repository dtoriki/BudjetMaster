using Dtoriki.Mail;

namespace Janus.Mail.Data.Queue;

/// <summary>
/// Определяет контракт чтения очереди писем и записи итогов отправки.
/// </summary>
public interface IMailQueueStore
{
    /// <summary>
    /// Берёт в отправку письмо, которое ждёт дольше остальных. До конца срока <paramref name="lease"/> его не получит никто другой.
    /// </summary>
    /// <param name="lease">Срок, на который письмо закрепляется за вызывающим.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Письмо либо <see langword="null"/>, если отправлять нечего.</returns>
    Task<QueuedLetter?> ClaimAsync(TimeSpan lease, CancellationToken cancellationToken = default);

    /// <summary>
    /// Расшифровывает письмо.
    /// </summary>
    /// <param name="letter">Письмо, взятое из очереди.</param>
    /// <returns>Письмо, готовое к отправке.</returns>
    MailLetter Unprotect(QueuedLetter letter);

    /// <summary>
    /// Отмечает письмо отправленным и стирает его содержимое.
    /// </summary>
    /// <param name="letter">Письмо, взятое из очереди.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после записи.</returns>
    Task CompleteAsync(QueuedLetter letter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает письмо в очередь до следующей попытки.
    /// </summary>
    /// <param name="letter">Письмо, взятое из очереди.</param>
    /// <param name="delay">Пауза до следующей попытки.</param>
    /// <param name="error">Причина неудачи без сведений о получателе.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после записи.</returns>
    Task RetryAsync(QueuedLetter letter, TimeSpan delay, string error, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отмечает письмо неотправленным и стирает его содержимое.
    /// </summary>
    /// <param name="letter">Письмо, взятое из очереди.</param>
    /// <param name="error">Причина неудачи без сведений о получателе.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, завершающаяся после записи.</returns>
    Task AbandonAsync(QueuedLetter letter, string error, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет записи об обработанных письмах.
    /// </summary>
    /// <param name="age">Наименьший возраст удаляемой записи, считая от завершения обработки.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Число удалённых записей.</returns>
    Task<int> DeleteCompletedAsync(TimeSpan age, CancellationToken cancellationToken = default);
}
