

/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс JanusMailLayout.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Все части содержимого попадают в письмо экранированными.
 * 2. Письмо не зависит от картинок и стилей, которые почтовые программы отбрасывают.
 */

using Dtoriki.Mail;
using Janus.Mail.Layout.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Janus.Mail.Layout.Tests;

public partial class JanusMailLayoutTests
{
    /*
     * Этот тест проверяет, что значения вставлены в разметку и не могут её изменить.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("&lt;b&gt;title")]
    [InlineData("&lt;b&gt;intro")]
    [InlineData("&lt;b&gt;action")]
    [InlineData("&lt;b&gt;outro")]
    [InlineData("href=\"https://example.test/?a=1&amp;b=2\"")]
    public void Render_ContainsEncodedPart(string expected)
    {
        // Arrange
        IMailLayout layout = CreateLayout();

        // Act
        string html = layout.Render(CreateContent());

        // Assert
        Assert.Contains(expected, html);
    }

    /*
     * Этот тест проверяет, что в письме нет того, что почтовые программы блокируют или вырезают.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("<img")]
    [InlineData("<svg")]
    [InlineData("<style")]
    [InlineData("<b>")]
    public void Render_DoesNotContainUnsupportedPart(string unexpected)
    {
        // Arrange
        IMailLayout layout = CreateLayout();

        // Act
        string html = layout.Render(CreateContent());

        // Assert
        Assert.DoesNotContain(unexpected, html);
    }

    private static IMailLayout CreateLayout()
    {
        return new ServiceCollection()
            .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
            .AddJanusMailLayout()
            .BuildServiceProvider()
            .GetRequiredService<IMailLayout>();
    }

    private static MailContent CreateContent()
    {
        return new MailContent("<b>title", "<b>intro", "<b>action", "https://example.test/?a=1&b=2", "<b>outro");
    }
}
