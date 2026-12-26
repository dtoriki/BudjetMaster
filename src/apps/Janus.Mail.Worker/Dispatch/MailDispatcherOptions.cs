namespace Janus.Mail.Worker.Dispatch;

/// <summary>
/// Параметры отправки писем из очереди.
/// </summary>
public sealed class MailDispatcherOptions
{
    /// <summary>
    /// Имя секции конфигурации, из которой загружаются параметры.
    /// </summary>
    public const string SECTION_NAME = "MailDispatcher";

    /// <summary>
    /// Возвращает или задаёт паузу между проверками пустой очереди. Значение по умолчанию — 2 секунды.
    /// </summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Возвращает или задаёт предельное время отправки одного письма. Значение по умолчанию — 2 минуты.
    /// </summary>
    public TimeSpan SendTimeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Возвращает или задаёт число попыток отправить одно письмо. Значение по умолчанию — 8.
    /// </summary>
    public int MaxAttempts { get; set; } = 8;

    /// <summary>
    /// Возвращает или задаёт паузу после первой неудачи. Каждая следующая пауза вдвое длиннее. Значение по умолчанию — 30 секунд.
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Возвращает или задаёт наибольшую паузу между попытками. Значение по умолчанию — 1 час.
    /// </summary>
    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Возвращает или задаёт срок хранения записей об обработанных письмах. Значение по умолчанию — 30 дней.
    /// </summary>
    public TimeSpan RetentionPeriod { get; set; } = TimeSpan.FromDays(30);
}
