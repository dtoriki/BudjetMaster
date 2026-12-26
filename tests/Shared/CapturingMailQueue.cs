using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Dtoriki.Mail;

namespace Dtoriki.Testing;

// Вместо отправки складывает письма в память. Со свойством IsUnavailable отказывает, как очередь с недоступной базой.
internal sealed class CapturingMailQueue : IMailQueue
{
    private readonly ConcurrentQueue<MailLetter> _letters = new();

    public IReadOnlyList<MailLetter> Letters => _letters.ToArray();

    public bool IsUnavailable { get; set; }

    public Task EnqueueAsync(MailLetter letter, CancellationToken cancellationToken = default)
    {
        if (IsUnavailable)
        {
            throw new InvalidOperationException("Очередь недоступна.");
        }

        _letters.Enqueue(letter);

        return Task.CompletedTask;
    }

    // Разбирает ссылку из текста письма так же, как это сделал бы браузер.
    public static (Guid UserId, string Code) ReadLink(MailLetter letter)
    {
        Match match = Regex.Match(letter.TextBody, @"userId=(?<id>[0-9a-f-]{36})&code=(?<code>[\w-]+)");

        return (Guid.Parse(match.Groups["id"].Value), match.Groups["code"].Value);
    }
}
