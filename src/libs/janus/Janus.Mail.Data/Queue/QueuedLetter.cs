namespace Janus.Mail.Data.Queue;

/// <summary>
/// Письмо, взятое из очереди в отправку.
/// </summary>
/// <param name="Id">Идентификатор письма.</param>
/// <param name="Attempt">Номер начатой попытки, начиная с 1.</param>
/// <param name="ExpiresAtUtc">Время в UTC, после которого письмо бесполезно, либо <see langword="null"/>, если срока нет.</param>
/// <param name="Payload">Зашифрованное письмо.</param>
public sealed record QueuedLetter(Guid Id, int Attempt, DateTime? ExpiresAtUtc, byte[] Payload);
