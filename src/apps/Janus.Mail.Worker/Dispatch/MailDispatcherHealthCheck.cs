using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Janus.Mail.Worker.Dispatch;

// Приложение без работающей отправки отвечает на запросы как обычно, поэтому проверяется сама работа с очередью.
internal sealed class MailDispatcherHealthCheck : IHealthCheck
{
    private static readonly TimeSpan _tolerance = TimeSpan.FromMinutes(1);

    private readonly MailDispatcher _dispatcher;
    private readonly MailDispatcherOptions _options;
    private readonly TimeProvider _timeProvider;

    public MailDispatcherHealthCheck(MailDispatcher dispatcher, IOptions<MailDispatcherOptions> options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dispatcher = dispatcher;
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        TimeSpan silence = _timeProvider.GetUtcNow() - _dispatcher.LastSuccessAt;
        TimeSpan allowed = _options.PollInterval + _options.SendTimeout + _tolerance;

        return Task.FromResult(silence <= allowed
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"Очередь писем не обрабатывается уже {silence:g}."));
    }
}
