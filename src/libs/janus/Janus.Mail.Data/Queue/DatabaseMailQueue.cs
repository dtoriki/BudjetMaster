using Dtoriki.Mail;
using Janus.Mail.Data.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace Janus.Mail.Data.Queue;

// Собственная область служб нужна потому, что в Blazor Server контекст данных привязан к соединению.
internal sealed class DatabaseMailQueue : IMailQueue
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly LetterProtector _protector;
    private readonly TimeProvider _timeProvider;

    public DatabaseMailQueue(IServiceScopeFactory serviceScopeFactory, LetterProtector protector, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _serviceScopeFactory = serviceScopeFactory;
        _protector = protector;
        _timeProvider = timeProvider;
    }

    public async Task EnqueueAsync(MailLetter letter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(letter);

        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        JanusMailContext context = scope.ServiceProvider.GetRequiredService<JanusMailContext>();

        context.Letters.Add(new QueuedLetterEntity()
        {
            Id = Guid.CreateVersion7(),
            Status = QueuedLetterStatus.Pending,
            Payload = _protector.Protect(letter),
            NextAttemptAtUtc = now,
            ExpiresAtUtc = now + letter.Lifetime,
        });

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
