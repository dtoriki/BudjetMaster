/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс JanusThemeProvider.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Режим, полученный из браузера, становится текущим, неизвестный считается системным.
 * 2. Признак тёмной темы берётся из браузера.
 * 3. Выбранный режим передаётся в браузер.
 */

using Janus.Mud.Components;
using Moq;

namespace Janus.Mud.Tests;

public partial class JanusThemeProviderTests
{
    /*
     * Этот тест проверяет, что метод OnThemeChanged распознаёт имя режима,
     * а при неизвестном имени выбирает системный режим.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("light", JanusThemeMode.Light)]
    [InlineData("dark", JanusThemeMode.Dark)]
    [InlineData("system", JanusThemeMode.System)]
    [InlineData("неизвестный", JanusThemeMode.System)]
    public async Task OnThemeChanged_SetsMode_WhenBrowserReportsIt(string mode, JanusThemeMode expected)
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        JanusThemeProvider provider = await RenderAndRunAsync(renderer, target =>
        {
            target.OnThemeChanged(mode, isDark: false);

            return Task.CompletedTask;
        });

        // Assert
        Assert.Equal(expected, provider.Mode);
    }

    /*
     * Этот тест проверяет, что метод OnThemeChanged запоминает признак тёмной темы.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnThemeChanged_SetsIsDark_WhenBrowserReportsIt(bool isDark)
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        JanusThemeProvider provider = await RenderAndRunAsync(renderer, target =>
        {
            target.OnThemeChanged("system", isDark);

            return Task.CompletedTask;
        });

        // Assert
        Assert.Equal(isDark, provider.IsDark);
    }

    /*
     * Этот тест проверяет, что метод SetModeAsync передаёт скрипту страницы имя выбранного режима.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(JanusThemeMode.Light, "light")]
    [InlineData(JanusThemeMode.Dark, "dark")]
    [InlineData(JanusThemeMode.System, "system")]
    public async Task SetModeAsync_CallsBrowser_WithModeName(JanusThemeMode mode, string expectedName)
    {
        // Arrange
        await using ComponentRenderer renderer = new();

        // Act
        await RenderAndRunAsync(renderer, target => target.SetModeAsync(mode));

        // Assert
        Assert.Equal(["janusTheme.setMode", expectedName], FindBrowserCall(renderer));
    }

    // Возвращает имя единственной вызванной функции JavaScript и её аргументы.
    private static object?[] FindBrowserCall(ComponentRenderer renderer)
    {
        IInvocation invocation = Assert.Single(renderer.JsRuntime.Invocations);

        return [invocation.Arguments[0], .. (object?[])invocation.Arguments[1]];
    }

    private static async Task<JanusThemeProvider> RenderAndRunAsync(ComponentRenderer renderer, Func<JanusThemeProvider, Task> action)
    {
        JanusThemeProvider? provider = null;
        Dictionary<string, object?> parameters = new()
        {
            [nameof(JanusThemeProvider.ChildContent)] = ThemeProbe.CreateContent(captured => provider = captured),
        };

        await renderer.RenderAsync<JanusThemeProvider>(parameters, () => action(provider!));

        return provider!;
    }
}
