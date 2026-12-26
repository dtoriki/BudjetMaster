/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс CircuitCultureHandler.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Событие страницы обрабатывается на выбранном языке.
 * 2. До выбора действует язык, которым страница открыта.
 */

using System.Globalization;
using Dtoriki.Blazor.Localization.Server;

namespace Dtoriki.Blazor.Localization.Tests;

public partial class CircuitCultureHandlerTests
{
    /*
     * Этот тест проверяет, с какой культурой выполняется событие страницы, открытой на русском языке.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData(null, "ru")]
    [InlineData("en", "en")]
    public async Task InboundActivity_UsesSelectedLanguage(string? selected, string expected)
    {
        // Arrange
        CircuitCulture culture = new();
        if (selected is not null)
        {
            culture.Select(CultureInfo.GetCultureInfo(selected));
        }

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
        string actual = null;
        CircuitCultureHandler handler = new(culture);

        // Act
        await handler.CreateInboundActivityHandler(_ =>
        {
            actual = CultureInfo.CurrentUICulture.Name;

            return Task.CompletedTask;
        })(null);

        // Assert
        Assert.Equal(expected, actual);
    }
}
