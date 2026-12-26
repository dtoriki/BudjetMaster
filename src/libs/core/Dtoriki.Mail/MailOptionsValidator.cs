using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Dtoriki.Mail;

internal sealed class MailOptionsValidator : IValidateOptions<MailOptions>
{
    private const int PORT_MAX = 65535;

    public ValidateOptionsResult Validate(string? name, MailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            failures.Add($"Не задан сервер SMTP: {MailOptions.SECTION_NAME}:{nameof(MailOptions.Host)}.");
        }

        if (options.Port is < 1 or > PORT_MAX)
        {
            failures.Add($"Порт вне допустимых границ: {MailOptions.SECTION_NAME}:{nameof(MailOptions.Port)}.");
        }

        if (!MailboxAddress.TryParse(options.FromAddress, out _))
        {
            failures.Add($"Не задан или неверен адрес отправителя: {MailOptions.SECTION_NAME}:{nameof(MailOptions.FromAddress)}.");
        }

        // Только эти режимы гарантируют, что пароль не уйдёт по открытому соединению.
        if (!string.IsNullOrEmpty(options.UserName)
            && options.Security is not (SecureSocketOptions.StartTls or SecureSocketOptions.SslOnConnect))
        {
            failures.Add(
                $"Вход на сервер SMTP требует шифрования: {MailOptions.SECTION_NAME}:{nameof(MailOptions.Security)} "
                + $"должен быть {nameof(SecureSocketOptions.StartTls)} или {nameof(SecureSocketOptions.SslOnConnect)}.");
        }

        if (options.Timeout <= TimeSpan.Zero)
        {
            failures.Add($"Предельное время должно быть больше нуля: {MailOptions.SECTION_NAME}:{nameof(MailOptions.Timeout)}.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
