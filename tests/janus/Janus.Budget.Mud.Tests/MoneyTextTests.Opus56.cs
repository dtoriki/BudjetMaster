/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс MoneyText.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Вывод суммы по правилам русского и английского языков, с копейками и без них.
 * 2. Чтение суммы с пробелами, запятой, точкой и разделителями тысяч.
 * 3. Отказ на тексте, который не является суммой.
 */

using System.Globalization;

namespace Janus.Budget.Mud.Tests;

public partial class MoneyTextTests
{
    /*
     * Этот тест проверяет вывод изменения остатка: знак, разделители и копейки.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("ru", "1234567", "+1\u00a0234\u00a0567\u00a0₽")]
    [InlineData("ru", "-1250.5", "\u22121\u00a0250,50\u00a0₽")]
    [InlineData("ru", "0", "0\u00a0₽")]
    [InlineData("en", "-1250.5", "\u22121,250.50\u00a0₽")]
    public void FormatChange_ReturnsText_InCurrentCulture(string language, string amount, string expected)
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language);

        // Act
        string text = MoneyText.FormatChange(decimal.Parse(amount, CultureInfo.InvariantCulture));

        // Assert
        Assert.Equal(expected, text);
    }

    /*
     * Этот тест проверяет суммы, которые пользователь может ввести или вставить.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("1250", "1250")]
    [InlineData("1 250,5", "1250.5")]
    [InlineData("1\u00a0250.55", "1250.55")]
    [InlineData("1,250", "1250")]
    [InlineData("1,250.75", "1250.75")]
    [InlineData("1.234.567", "1234567")]
    [InlineData("\u221215", "-15")]
    [InlineData("0,5", "0.5")]
    public void TryParse_ReadsAmount(string text, string expected)
    {
        // Act
        _ = MoneyText.TryParse(text, out decimal amount);

        // Assert
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), amount);
    }

    /*
     * Этот тест проверяет, что текст, который не является суммой с копейками, отклоняется.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("сто")]
    [InlineData("0,125")]
    [InlineData("1,2345")]
    [InlineData("1000000000")]
    public void TryParse_ReturnsFalse_WhenTextIsNotAmount(string? text)
    {
        // Act
        bool isParsed = MoneyText.TryParse(text, out _);

        // Assert
        Assert.False(isParsed);
    }
}
