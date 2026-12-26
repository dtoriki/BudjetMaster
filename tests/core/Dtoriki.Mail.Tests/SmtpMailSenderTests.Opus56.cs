/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы SmtpMailSender и MailOptionsValidator.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Письмо содержит отправителя, получателя, тему и обе формы текста.
 * 2. Перевод строки в теме не добавляет в письмо новых заголовков.
 * 3. Неполные настройки и вход без шифрования отклоняются.
 */

using MailKit.Security;
using MimeKit;

namespace Dtoriki.Mail.Tests;

public partial class SmtpMailSenderTests
{
    /*
     * Этот тест проверяет, что части письма переносятся в сообщение.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("from", "\"Janus\" <noreply@example.test>")]
    [InlineData("to", "user@example.test")]
    [InlineData("subject", "Тема")]
    [InlineData("text", "текст")]
    [InlineData("html", "<p>разметка</p>")]
    public void CreateMessage_CopiesLetter(string part, string expected)
    {
        // Arrange
        MailLetter letter = new("user@example.test", "Тема", "текст", "<p>разметка</p>");

        // Act
        using MimeMessage message = SmtpMailSender.CreateMessage(letter, CreateOptions());
        string? actual = part switch
        {
            "from" => message.From.ToString(),
            "to" => message.To.ToString(),
            "subject" => message.Subject,
            "text" => message.TextBody,
            _ => message.HtmlBody,
        };

        // Assert
        Assert.Equal(expected, actual);
    }

    /*
     * Этот тест проверяет, что через тему нельзя добавить получателя.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void CreateMessage_DoesNotAddHeader_WhenSubjectContainsLineBreak()
    {
        // Arrange
        MailLetter letter = new("user@example.test", "Тема\r\nBcc: other@example.test", "текст", "текст");
        using MemoryStream stream = new();

        // Act
        using MimeMessage message = SmtpMailSender.CreateMessage(letter, CreateOptions());
        message.WriteTo(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        using MimeMessage parsed = MimeMessage.Load(stream, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(parsed.Bcc);
    }

    /*
     * Этот тест проверяет, какие настройки допустимы.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("smtp.test", "noreply@example.test", null, SecureSocketOptions.None, true)]
    [InlineData("smtp.test", "noreply@example.test", "user", SecureSocketOptions.StartTls, true)]
    [InlineData("smtp.test", "noreply@example.test", "user", SecureSocketOptions.SslOnConnect, true)]
    [InlineData("smtp.test", "noreply@example.test", "user", SecureSocketOptions.None, false)]
    [InlineData("smtp.test", "noreply@example.test", "user", SecureSocketOptions.StartTlsWhenAvailable, false)]
    [InlineData("", "noreply@example.test", null, SecureSocketOptions.None, false)]
    [InlineData("smtp.test", "", null, SecureSocketOptions.None, false)]
    public void Validate_ChecksOptions(string host, string fromAddress, string? userName, SecureSocketOptions security, bool expected)
    {
        // Arrange
        MailOptions options = new() { Host = host, FromAddress = fromAddress, UserName = userName, Security = security };

        // Act
        bool isValid = new MailOptionsValidator().Validate(name: null, options).Succeeded;

        // Assert
        Assert.Equal(expected, isValid);
    }

    private static MailOptions CreateOptions()
    {
        return new MailOptions { FromAddress = "noreply@example.test", FromName = "Janus" };
    }
}
