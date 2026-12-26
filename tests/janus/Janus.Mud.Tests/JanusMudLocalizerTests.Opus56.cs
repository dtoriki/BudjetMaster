/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс JanusMudLocalizer.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Подписи MudBlazor переведены на язык страницы.
 * 2. Для подписи без перевода остаётся текст MudBlazor.
 */

using System.Globalization;
using Janus.Mud.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;

namespace Janus.Mud.Tests;

public partial class JanusMudLocalizerTests
{
    /*
     * Этот тест проверяет, что подпись кнопки календаря выводится на языке страницы.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("ru", "Следующий месяц: май")]
    [InlineData("en", "Next month: май")]
    public void Indexer_ReturnsTranslation_InCurrentCulture(string language, string expected)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        MudLocalizer localizer = CreateLocalizer();

        // Act
        string text = localizer["MudBaseDatePicker_NextMonth", "май"];

        // Assert
        Assert.Equal(expected, text);
    }

    /*
     * Этот тест проверяет, что для незнакомого ключа перевод помечен отсутствующим: тогда MudBlazor берёт свой текст.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Indexer_ReportsMissingTranslation_WhenKeyIsUnknown()
    {
        // Arrange
        MudLocalizer localizer = CreateLocalizer();

        // Act
        bool isMissing = localizer["MudInput_Clear"].ResourceNotFound;

        // Assert
        Assert.True(isMissing);
    }

    private static MudLocalizer CreateLocalizer()
    {
        return new ServiceCollection()
            .AddLogging()
            .AddLocalization()
            .AddJanusMud()
            .BuildServiceProvider()
            .GetRequiredService<MudLocalizer>();
    }
}
