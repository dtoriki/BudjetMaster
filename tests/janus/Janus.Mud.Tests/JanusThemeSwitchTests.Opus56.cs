/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс JanusThemeSwitch.
 *
 * Тесты покрывают следующие аспекты:
 * 1. У каждой кнопки есть доступное имя.
 * 2. Нажатой отмечена кнопка выбранного режима.
 */

using System.Text.RegularExpressions;
using Janus.Mud.Components;

namespace Janus.Mud.Tests;

public partial class JanusThemeSwitchTests
{
    /*
     * Этот тест проверяет, что переключатель выводит кнопку с доступным именем для каждого режима.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("Светлая тема")]
    [InlineData("Тема системы")]
    [InlineData("Тёмная тема")]
    public async Task JanusThemeSwitch_RendersNamedButton_ForEachMode(string label)
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        string html = await renderer.RenderAsync<JanusThemeSwitch>([]);

        // Assert
        Assert.Contains($"aria-label=\"{label}\"", html);
    }

    /*
     * Этот тест проверяет, что нажатой отмечена только кнопка режима, который пришёл из браузера.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("light", "Светлая тема")]
    [InlineData("system", "Тема системы")]
    [InlineData("dark", "Тёмная тема")]
    public async Task JanusThemeSwitch_MarksButtonPressed_WhenModeIsSelected(string mode, string expectedLabel)
    {
        // Arrange
        await using ComponentRenderer renderer = new();
        JanusThemeProvider? provider = null;
        Dictionary<string, object?> parameters = new()
        {
            [nameof(JanusThemeProvider.ChildContent)] = ThemeProbe.CreateContent(captured => provider = captured, withSwitch: true),
        };

        // Act
        string html = await renderer.RenderAsync<JanusThemeProvider>(parameters, () =>
        {
            provider!.OnThemeChanged(mode, isDark: false);

            return Task.CompletedTask;
        });

        // Assert
        Assert.Equal([expectedLabel], FindPressedLabels(html));
    }

    private static string[] FindPressedLabels(string html)
    {
        return Regex.Matches(html, "<button[^>]*>")
            .Select(match => match.Value)
            .Where(tag => tag.Contains("aria-pressed=\"true\""))
            .Select(tag => Regex.Match(tag, "aria-label=\"([^\"]*)\"").Groups[1].Value)
            .ToArray();
    }
}
