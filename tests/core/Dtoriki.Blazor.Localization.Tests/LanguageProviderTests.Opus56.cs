/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются классы LanguageProvider и LocalizedComponentBase.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Компонент со словарём выводится на выбранном языке и сохраняет введённое.
 * 2. Недоступный язык ничего не меняет.
 * 3. Операция, начатая до смены языка, выводит итог на новом языке.
 */

using System.Globalization;

namespace Dtoriki.Blazor.Localization.Tests;

public partial class LanguageProviderTests
{
    /*
     * Этот тест проверяет, что после выбора языка компонент выводится на нём, а введённое значение остаётся.
     * Язык, которого нет среди доступных, пропускается.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("en", "[en:text]")]
    [InlineData("EN", "[en:text]")]
    [InlineData("ru", "[ru:text]")]
    [InlineData("de", "[ru:text]")]
    [InlineData("", "[ru:text]")]
    public async Task OnLanguageChanged_RendersContent_InSelectedLanguage(string language, string expected)
    {
        // Arrange
        LanguageProbe probe = null;
        await using LanguagePage page = await LanguagePage.OpenAsync(LanguageProbe.CreateContent(captured => probe = captured));
        await page.ExecuteAsync(() =>
        {
            probe.Enter("text");

            return Task.CompletedTask;
        });

        // Act
        await page.ChangeLanguageAsync(language);

        // Assert
        Assert.Equal(expected, await page.GetHtmlAsync());
    }

    /*
     * Этот тест проверяет, что операция, которая началась до смены языка, выводит итог на новом языке,
     * хотя сама продолжается с прежней культурой.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public async Task Localizer_ReadsPageLanguage_WhenOperationStartedBeforeChange()
    {
        // Arrange
        LanguageProbe probe = null;
        TaskCompletionSource languageChanged = new();
        await using LanguagePage page = await LanguagePage.OpenAsync(LanguageProbe.CreateContent(captured => probe = captured));
        Task operation = page.ExecuteAsync(async () =>
        {
            await languageChanged.Task;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
            probe.Enter("done");
        });
        await page.ChangeLanguageAsync("en");

        // Act
        languageChanged.SetResult();
        await operation;

        // Assert
        Assert.Equal("[en:done]", await page.GetHtmlAsync());
    }
}
