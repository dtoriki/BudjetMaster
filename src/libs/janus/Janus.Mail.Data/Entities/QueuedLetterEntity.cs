using Dtoriki.Data.Core.Entities;

namespace Janus.Mail.Data.Entities;

/// <summary>
/// Письмо в очереди. Получатель, тема и текст хранятся только в зашифрованном виде и стираются, когда письмо обработано.
/// </summary>
/// <exception cref="ArgumentException"/>
/// <exception cref="ArgumentOutOfRangeException"/>
/// <exception cref="InvalidOperationException"/>
public sealed class QueuedLetterEntity : EntityBase<Guid>
{
    /// <summary>
    /// Возвращает или задаёт состояние письма.
    /// </summary>
    public QueuedLetterStatus Status { get; set; }

    /// <summary>
    /// Возвращает или задаёт зашифрованное письмо либо <see langword="null"/>, если оно уже обработано.
    /// </summary>
    public byte[]? Payload { get; set; }

    /// <summary>
    /// Возвращает или задаёт число начатых попыток отправки.
    /// </summary>
    public int Attempts { get; set; }

    /// <summary>
    /// Возвращает или задаёт время в UTC, раньше которого письмо нельзя взять в отправку.
    /// </summary>
    public DateTime NextAttemptAtUtc { get; set; }

    /// <summary>
    /// Возвращает или задаёт время в UTC, после которого письмо бесполезно, либо <see langword="null"/>, если срока нет.
    /// </summary>
    public DateTime? ExpiresAtUtc { get; set; }

    /// <summary>
    /// Возвращает или задаёт время в UTC, когда письмо отправлено или признано неотправленным.
    /// </summary>
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>
    /// Возвращает или задаёт причину последней неудачи без сведений о получателе.
    /// </summary>
    public string? LastError { get; set; }

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="QueuedLetterEntity"/>.
    /// </summary>
    public QueuedLetterEntity() : base()
    {
    }
}
