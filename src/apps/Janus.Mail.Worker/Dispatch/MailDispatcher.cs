using Dtoriki.Mail;
using Janus.Mail.Data.Queue;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Janus.Mail.Worker.Dispatch;

internal sealed class MailDispatcher : BackgroundService
{
    private const int PERMANENT_FAILURE_CODE = 500;
    private const int MAX_BACKOFF_SHIFT = 20;
    private const string EXPIRED_REASON = "Истёк срок действия письма.";

    // Запас сверх времени отправки: за него нужно успеть записать итог, пока письмо не взял другой экземпляр.
    private static readonly TimeSpan _leaseMargin = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IMailSender _sender;
    private readonly MailDispatcherOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MailDispatcher> _logger;

    private long _lastSuccessTicks;
    private DateTimeOffset _nextCleanupAt;

    // Время последнего удачного обращения к очереди. До первого — время создания службы.
    public DateTimeOffset LastSuccessAt => new(Interlocked.Read(ref _lastSuccessTicks), TimeSpan.Zero);

    public MailDispatcher(
        IServiceScopeFactory serviceScopeFactory,
        IMailSender sender,
        IOptions<MailDispatcherOptions> options,
        TimeProvider timeProvider,
        ILogger<MailDispatcher> logger)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceScopeFactory = serviceScopeFactory;
        _sender = sender;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
        _lastSuccessTicks = timeProvider.GetUtcNow().UtcTicks;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            bool isProcessed = false;

            try
            {
                isProcessed = await ProcessNextAsync(stoppingToken).ConfigureAwait(false);
                await CleanUpAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Очередь писем сейчас недоступна, будет повтор.");
            }

            if (!isProcessed)
            {
                await Task.Delay(_options.PollInterval, _timeProvider, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    // Возвращает false, если очередь пуста.
    internal async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        IMailQueueStore store = scope.ServiceProvider.GetRequiredService<IMailQueueStore>();

        QueuedLetter? letter = await store.ClaimAsync(_options.SendTimeout + _leaseMargin, cancellationToken).ConfigureAwait(false);
        Interlocked.Exchange(ref _lastSuccessTicks, _timeProvider.GetUtcNow().UtcTicks);

        if (letter is null)
        {
            return false;
        }

        /*
         * Дальше остановка приложения не учитывается: прерванную отправку сервер мог уже принять,
         * и повтор прислал бы письмо дважды. Время ограничивает SendTimeout.
         */
        if (letter.ExpiresAtUtc <= _timeProvider.GetUtcNow().UtcDateTime)
        {
            _logger.LogWarning("Письмо {LetterId} не отправлено: истёк срок его действия.", letter.Id);
            await store.AbandonAsync(letter, EXPIRED_REASON, CancellationToken.None).ConfigureAwait(false);

            return true;
        }

        try
        {
            using CancellationTokenSource timeout = new(_options.SendTimeout, _timeProvider);
            await _sender.SendAsync(store.Unprotect(letter), timeout.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            await HandleFailureAsync(store, letter, exception).ConfigureAwait(false);

            return true;
        }

        await store.CompleteAsync(letter, CancellationToken.None).ConfigureAwait(false);
        _logger.LogInformation("Письмо {LetterId} отправлено с попытки {Attempt}.", letter.Id, letter.Attempt);

        return true;
    }

    internal async Task CleanUpAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (now < _nextCleanupAt)
        {
            return;
        }

        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();

        int deletedCount = await scope.ServiceProvider
            .GetRequiredService<IMailQueueStore>()
            .DeleteCompletedAsync(_options.RetentionPeriod, cancellationToken)
            .ConfigureAwait(false);

        _nextCleanupAt = now + _cleanupInterval;

        if (deletedCount > 0)
        {
            _logger.LogInformation("Удалено записей об обработанных письмах: {Count}.", deletedCount);
        }
    }

    private async Task HandleFailureAsync(IMailQueueStore store, QueuedLetter letter, Exception exception)
    {
        string error = Describe(exception);

        if (letter.Attempt >= _options.MaxAttempts || IsPermanent(exception))
        {
            _logger.LogError(exception, "Письмо {LetterId} не отправлено, попыток: {Attempts}.", letter.Id, letter.Attempt);
            await store.AbandonAsync(letter, error, CancellationToken.None).ConfigureAwait(false);

            return;
        }

        TimeSpan delay = GetRetryDelay(letter.Attempt);
        _logger.LogWarning(exception, "Письмо {LetterId} не отправлено с попытки {Attempt}, повтор через {Delay}.", letter.Id, letter.Attempt, delay);
        await store.RetryAsync(letter, delay, error, CancellationToken.None).ConfigureAwait(false);
    }

    private TimeSpan GetRetryDelay(int attempt)
    {
        double multiplier = 1 << Math.Min(attempt - 1, MAX_BACKOFF_SHIFT);
        double seconds = Math.Min(_options.RetryDelay.TotalSeconds * multiplier, _options.MaxRetryDelay.TotalSeconds);

        return TimeSpan.FromSeconds(seconds);
    }

    // Коды 5xx и неверный адрес означают, что повтор закончится тем же отказом.
    private static bool IsPermanent(Exception exception)
    {
        return exception is ParseException
            || (exception is SmtpCommandException commandException && (int)commandException.StatusCode >= PERMANENT_FAILURE_CODE);
    }

    // Текст ответа сервера может содержать адрес получателя, поэтому в базу попадают только тип ошибки и код.
    private static string Describe(Exception exception)
    {
        return exception is SmtpCommandException commandException
            ? $"{nameof(SmtpCommandException)} {(int)commandException.StatusCode}"
            : exception.GetType().Name;
    }
}
