using System.Linq.Expressions;
using Dtoriki.Mail;
using Janus.Mail.Data.Entities;
using Janus.Mail.Data.FluentConfigurations;
using Microsoft.EntityFrameworkCore;

namespace Janus.Mail.Data.Queue;

internal sealed class MailQueueStore : IMailQueueStore
{
    private readonly JanusMailContext _context;
    private readonly LetterProtector _protector;
    private readonly TimeProvider _timeProvider;

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    public MailQueueStore(JanusMailContext context, LetterProtector protector, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _context = context;
        _protector = protector;
        _timeProvider = timeProvider;
    }

    /*
     * Попытка засчитывается сразу, вместе с закреплением письма. Если процесс упадёт во время отправки,
     * письмо освободится само, когда истечёт срок, а падающее раз за разом письмо не будет отправляться вечно.
     */
    public async Task<QueuedLetter?> ClaimAsync(TimeSpan lease, CancellationToken cancellationToken = default)
    {
        while (true)
        {
            DateTime now = UtcNow;

            QueuedLetterEntity? candidate = await _context.Letters
                .AsNoTracking()
                .Where(letter => letter.Status == QueuedLetterStatus.Pending && letter.NextAttemptAtUtc <= now)
                .OrderBy(letter => letter.NextAttemptAtUtc)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (candidate is null)
            {
                return null;
            }

            QueuedLetter claimed = new(candidate.Id, candidate.Attempts + 1, candidate.ExpiresAtUtc, candidate.Payload ?? []);
            DateTime leasedUntil = now + lease;

            int claimedCount = await _context.Letters
                .Where(IsOwnedBy(candidate.Id, candidate.Attempts))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(letter => letter.Attempts, claimed.Attempt)
                        .SetProperty(letter => letter.NextAttemptAtUtc, leasedUntil)
                        .SetProperty(letter => letter.LastUpdatedAtUtc, now),
                    cancellationToken)
                .ConfigureAwait(false);

            // Ноль строк означает, что письмо только что взял другой экземпляр: берём следующее.
            if (claimedCount > 0)
            {
                return claimed;
            }
        }
    }

    public MailLetter Unprotect(QueuedLetter letter)
    {
        ArgumentNullException.ThrowIfNull(letter);

        return _protector.Unprotect(letter.Payload);
    }

    public Task CompleteAsync(QueuedLetter letter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(letter);

        return FinishAsync(letter, QueuedLetterStatus.Sent, error: null, cancellationToken);
    }

    public async Task RetryAsync(QueuedLetter letter, TimeSpan delay, string error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(letter);
        ArgumentNullException.ThrowIfNull(error);

        DateTime now = UtcNow;
        DateTime nextAttempt = now + delay;
        string storedError = Truncate(error);

        await _context.Letters
            .Where(IsOwnedBy(letter.Id, letter.Attempt))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(entity => entity.NextAttemptAtUtc, nextAttempt)
                    .SetProperty(entity => entity.LastError, storedError)
                    .SetProperty(entity => entity.LastUpdatedAtUtc, now),
                cancellationToken)
            .ConfigureAwait(false);
    }

    public Task AbandonAsync(QueuedLetter letter, string error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(letter);
        ArgumentNullException.ThrowIfNull(error);

        return FinishAsync(letter, QueuedLetterStatus.Failed, Truncate(error), cancellationToken);
    }

    public Task<int> DeleteCompletedAsync(TimeSpan age, CancellationToken cancellationToken = default)
    {
        DateTime threshold = UtcNow - age;

        return _context.Letters
            .Where(letter => letter.Status != QueuedLetterStatus.Pending && letter.CompletedAtUtc < threshold)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task FinishAsync(QueuedLetter letter, QueuedLetterStatus status, string? error, CancellationToken cancellationToken)
    {
        DateTime now = UtcNow;

        await _context.Letters
            .Where(IsOwnedBy(letter.Id, letter.Attempt))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(entity => entity.Status, status)
                    .SetProperty(entity => entity.Payload, (byte[]?)null)
                    .SetProperty(entity => entity.LastError, error)
                    .SetProperty(entity => entity.CompletedAtUtc, now)
                    .SetProperty(entity => entity.LastUpdatedAtUtc, now),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /*
     * Номер попытки служит меткой владельца: он меняется при каждом закреплении, поэтому запись
     * того, чей срок истёк, не затронет письмо, которое уже взял другой.
     */
    private static Expression<Func<QueuedLetterEntity, bool>> IsOwnedBy(Guid id, int attempt)
    {
        return letter => letter.Id == id && letter.Attempts == attempt && letter.Status == QueuedLetterStatus.Pending;
    }

    private static string Truncate(string error)
    {
        return error.Length <= QueuedLetterConfiguration.ERROR_MAX_LENGTH
            ? error
            : error[..QueuedLetterConfiguration.ERROR_MAX_LENGTH];
    }
}
