using System.Text.Json;
using Dtoriki.Mail;
using Microsoft.AspNetCore.DataProtection;

namespace Janus.Mail.Data.Queue;

// В письмах есть действующие ссылки для смены пароля: без шифрования их прочитал бы любой, кому видна таблица.
internal sealed class LetterProtector
{
    private const string PURPOSE = "Janus.Mail.Queue";

    private readonly IDataProtector _protector;

    public LetterProtector(IDataProtectionProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        _protector = provider.CreateProtector(PURPOSE);
    }

    public byte[] Protect(MailLetter letter)
    {
        return _protector.Protect(JsonSerializer.SerializeToUtf8Bytes(letter));
    }

    public MailLetter Unprotect(byte[] payload)
    {
        return JsonSerializer.Deserialize<MailLetter>(_protector.Unprotect(payload))
            ?? throw new JsonException("Письмо в очереди пустое.");
    }
}
