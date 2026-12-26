/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс JanusLanguageSwitch.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Для каждого доступного языка выводится кнопка с названием на этом языке.
 * 2. Нажатой отмечена кнопка действующего языка.
 */

using System.Globalization;
using System.Text.RegularExpressions;
using Janus.Mud.Components;

namespace Janus.Mud.Tests;

public partial class JanusLanguageSwitchTests
{
    /*
     * Этот тест проверяет, что кнопка называет язык на нём самом и передаёт его имя скрипту.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("data-set-language=\"ru\"[^>]*aria-label=\"Русский\"")]
    [InlineData("data-set-language=\"en\"[^>]*aria-label=\"English\"")]
    public async Task JanusLanguageSwitch_RendersNamedButton_ForEachLanguage(string expectedPattern)
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        string html = await renderer.RenderAsync<JanusLanguageSwitch>([]);

        // Assert
        Assert.Matches(expectedPattern, html);
    }

    /*
     * Этот тест проверяет, что нажатой отмечена только кнопка языка страницы.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("ru")]
    [InlineData("en")]
    public async Task JanusLanguageSwitch_MarksButtonPressed_ForCurrentLanguage(string language)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        await using ComponentRenderer renderer = new();

        // Act
        string html = await renderer.RenderAsync<JanusLanguageSwitch>([]);

        // Assert
        Assert.Equal([language], FindPressedLanguages(html));
    }

    private static string[] FindPressedLanguages(string html)
    {
        return Regex.Matches(html, "<button[^>]*data-set-language=\"(?<language>\\w+)\"[^>]*aria-pressed=\"true\"")
            .Select(match => match.Groups["language"].Value)
            .ToArray();
    }
}
