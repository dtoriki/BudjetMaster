using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Dtoriki.Mail;

/// <summary>
/// Отправляет письма по SMTP. Для каждого письма открывается отдельное соединение.
/// </summary>
/// <exception cref="ArgumentNullException"/>
/// <exception cref="OperationCanceledException"/>
/// <exception cref="ParseException"/>
/// <exception cref="SmtpCommandException"/>
/// <exception cref="SmtpProtocolException"/>
/// <exception cref="AuthenticationException"/>
/// <exception cref="SslHandshakeException"/>
/// <exception cref="IOException"/>
public sealed class SmtpMailSender : IMailSender
{
    private readonly MailOptions _options;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="SmtpMailSender"/>.
    /// </summary>
    /// <param name="options">Параметры отправки.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="options"/> равен <see langword="null"/>.</exception>
    public SmtpMailSender(IOptions<MailOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options.Value;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="letter"/> равно <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Выбрасывается, если операция отменена через <paramref name="cancellationToken"/>.</exception>
    /// <exception cref="ParseException">Выбрасывается, если адрес получателя нельзя разобрать.</exception>
    /// <exception cref="SmtpCommandException">Выбрасывается, если сервер отклонил письмо.</exception>
    /// <exception cref="SmtpProtocolException">Выбрасывается, если сервер нарушил протокол или закрыл соединение.</exception>
    /// <exception cref="AuthenticationException">Выбрасывается, если сервер не принял имя или пароль.</exception>
    /// <exception cref="SslHandshakeException">Выбрасывается, если не удалось установить защищённое соединение.</exception>
    /// <exception cref="IOException">Выбрасывается при обрыве соединения.</exception>
    public async Task SendAsync(MailLetter letter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(letter);

        using MimeMessage message = CreateMessage(letter, _options);
        using SmtpClient client = new() { Timeout = (int)_options.Timeout.TotalMilliseconds };

        await client.ConnectAsync(_options.Host, _options.Port, _options.Security, cancellationToken).ConfigureAwait(false);

        if (!string.IsNullOrEmpty(_options.UserName))
        {
            await client.AuthenticateAsync(_options.UserName, _options.Password ?? string.Empty, cancellationToken).ConfigureAwait(false);
        }

        await client.SendAsync(new SendRequest(message), cancellationToken).ConfigureAwait(false);

        // Письмо уже принято: ошибка при прощании с сервером не должна привести к повторной отправке.
        try
        {
            await client.DisconnectAsync(quit: true, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or SmtpProtocolException or OperationCanceledException)
        {
        }
    }

    internal static MimeMessage CreateMessage(MailLetter letter, MailOptions options)
    {
        MimeMessage message = new();
        message.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        message.To.Add(MailboxAddress.Parse(letter.To));
        message.Subject = letter.Subject;
        message.Body = new BodyBuilder { TextBody = letter.TextBody, HtmlBody = letter.HtmlBody }.ToMessageBody();

        return message;
    }
}
