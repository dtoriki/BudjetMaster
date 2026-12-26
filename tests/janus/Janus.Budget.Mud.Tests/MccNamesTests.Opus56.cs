/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит модульные тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируется класс MccNames.
 *
 * Тесты покрывают следующие аспекты:
 * 1. Название кода на языке страницы и вид кода, которого нет в справочнике.
 * 2. Поиск по коду и по части названия.
 */

using System.Globalization;
using Janus.Budget.Contracts;

namespace Janus.Budget.Mud.Tests;

public partial class MccNamesTests
{
    private static readonly MccDetails[] _mccs =
    [
        new MccDetails("5411", "Супермаркеты", "Supermarkets"),
        new MccDetails("5812", "Рестораны и кафе", "Restaurants"),
        new MccDetails("5814", "Фастфуд", "Fast food"),
    ];

    /*
     * Этот тест проверяет название кода на русском и английском, а также код не из справочника.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("ru", "5411", "Супермаркеты")]
    [InlineData("en", "5411", "Supermarkets")]
    [InlineData("ru", "1234", "MCC 1234")]
    public void GetName_ReturnsName_InPageLanguage(string language, string code, string expected)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        // Act
        string name = MccNames.GetName(_mccs, code);

        // Assert
        Assert.Equal(expected, name);
    }

    /*
     * Этот тест проверяет, какие коды предлагаются по введённому тексту.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [InlineData("", "5411,5812,5814")]
    [InlineData("5411 · Супермаркеты", "5411,5812,5814")]
    [InlineData("58", "5812,5814")]
    [InlineData(" КАФЕ ", "5812")]
    [InlineData("1234", "1234")]
    [InlineData("неизвестно", "")]
    public void Find_ReturnsCodes_ByCodeOrName(string text, string expected)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");

        // Act
        IEnumerable<string> codes = MccNames.Find(_mccs, text);

        // Assert
        Assert.Equal(expected, string.Join(',', codes));
    }
}
