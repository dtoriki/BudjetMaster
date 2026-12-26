namespace Dtoriki.Identity.Services.Accounts;

/// <summary>
/// Итог запроса письма для подтверждения адреса.
/// </summary>
public enum ConfirmationLetterStatus
{
    /// <summary>
    /// Письмо поставлено в очередь.
    /// </summary>
    Queued,

    /// <summary>
    /// Письмо не нужно: адрес уже подтверждён либо действующего пользователя с адресом нет.
    /// </summary>
    NotRequired,

    /// <summary>
    /// Исчерпан лимит писем этому пользователю.
    /// </summary>
    LimitExceeded,

    /// <summary>
    /// Очередь писем не приняла письмо.
    /// </summary>
    Unavailable,
}
