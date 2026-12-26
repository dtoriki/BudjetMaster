using MailKit.Security;

namespace Dtoriki.Mail;

/// <summary>
/// Параметры отправки писем по SMTP.
/// </summary>
public sealed class MailOptions
{
    /// <summary>
    /// Имя секции конфигурации, из которой загружаются параметры.
    /// </summary>
    public const string SECTION_NAME = "Mail";

    /// <summary>
    /// Возвращает или задаёт имя сервера SMTP.
    /// </summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт порт сервера SMTP. Значение по умолчанию — 587.
    /// </summary>
    public int Port { get; set; } = 587;

    /// <summary>
    /// Возвращает или задаёт способ шифрования соединения. По умолчанию STARTTLS обязателен.
    /// </summary>
    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.StartTls;

    /// <summary>
    /// Возвращает или задаёт имя для входа на сервер. Если оно пустое, вход не выполняется.
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Возвращает или задаёт пароль для входа на сервер.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Возвращает или задаёт адрес отправителя.
    /// </summary>
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт имя отправителя.
    /// </summary>
    public string FromName { get; set; } = string.Empty;

    /// <summary>
    /// Возвращает или задаёт предельное время одной операции с сервером. Значение по умолчанию — 30 секунд.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}
