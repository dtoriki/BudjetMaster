/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс JanusTheme.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Правила CSS содержат цвета обеих тем.
 * 2. Палитры MudBlazor используют цвета Janus.
 */

namespace Janus.Mud.Tests;

public partial class JanusThemeTests
{
    /*
     * Этот тест проверяет, что правило CSS каждой темы задаёт фон из её палитры.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("light", "#f7f0f4")]
    [InlineData("dark", "#120c17")]
    public void CssVariables_ContainsBackground_ForEachTheme(string themeName, string expectedColor)
    {
        // Arrange
        string pattern = $@":root\[data-janus-theme={themeName}\] \{{[^}}]*--janus-background: {expectedColor};";

        // Act
        string css = JanusTheme.CssVariables;

        // Assert
        Assert.Matches(pattern, css);
    }

    /*
     * Этот тест проверяет, что основной цвет светлой палитры MudBlazor — цвет кнопок Janus.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Theme_UsesActionColor_InLightPalette()
    {
        // Arrange
        MudBlazor.Utilities.MudColor expected = new(JanusPalette.Light.Action);

        // Act
        MudBlazor.Utilities.MudColor actual = JanusTheme.Theme.PaletteLight.Primary;

        // Assert
        Assert.Equal(expected, actual);
    }

    /*
     * Этот тест проверяет, что основной цвет тёмной палитры MudBlazor — цвет кнопок Janus.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Theme_UsesActionColor_InDarkPalette()
    {
        // Arrange
        MudBlazor.Utilities.MudColor expected = new(JanusPalette.Dark.Action);

        // Act
        MudBlazor.Utilities.MudColor actual = JanusTheme.Theme.PaletteDark.Primary;

        // Assert
        Assert.Equal(expected, actual);
    }
}
