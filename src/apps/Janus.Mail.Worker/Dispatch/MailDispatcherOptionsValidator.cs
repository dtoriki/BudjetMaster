using Microsoft.Extensions.Options;

namespace Janus.Mail.Worker.Dispatch;

internal sealed class MailDispatcherOptionsValidator : IValidateOptions<MailDispatcherOptions>
{
    public ValidateOptionsResult Validate(string? name, MailDispatcherOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        TimeSpan[] periods =
        [
            options.PollInterval,
            options.SendTimeout,
            options.RetryDelay,
            options.MaxRetryDelay,
            options.RetentionPeriod,
        ];

        return options.MaxAttempts >= 1 && periods.All(period => period > TimeSpan.Zero)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Все значения секции '{MailDispatcherOptions.SECTION_NAME}' должны быть больше нуля.");
    }
}
