namespace Janus.Mail.Data.Entities;

/// <summary>
/// Состояние письма в очереди.
/// </summary>
public enum QueuedLetterStatus
{
    /// <summary>
    /// Письмо ждёт отправки или повторной попытки.
    /// </summary>
    Pending,

    /// <summary>
    /// Письмо принято почтовым сервером.
    /// </summary>
    Sent,

    /// <summary>
    /// Письмо не отправлено, и попыток больше не будет.
    /// </summary>
    Failed,
}
