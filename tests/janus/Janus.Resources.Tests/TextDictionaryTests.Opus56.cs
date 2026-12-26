/*
 * Этот файл сгенерирован с помощью Claude Opus 5.6 (claude-opus-5-6).
 * Он содержит тесты, написанные с использованием xUnit.
 *
 * В этом файле тестируются словари *.resx всех проектов.
 *
 * Тесты покрывают следующие аспекты:
 * 1. В русском и английском словарях одни и те же ключи.
 * 2. Код читает ровно те ключи, которые есть в словаре: нет ни опечаток, ни лишних строк.
 * 3. Ключи передаются константами, а не строками.
 * 4. У перевода те же подстановки, что у оригинала.
 * 5. Перевод заполнен и не содержит кириллицы.
 */

using System.Text.RegularExpressions;

namespace Janus.Resources.Tests;

public partial class TextDictionaryTests
{
    public static TheoryData<string> Paths => new(TextDictionary.FindAll());

    /*
     * Этот тест проверяет, что у каждой строки есть перевод и нет переводов без строки.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [MemberData(nameof(Paths))]
    public void Translation_HasSameKeys(string path)
    {
        // Arrange
        TextDictionary dictionary = TextDictionary.Open(path);

        // Act
        IEnumerable<string> translated = dictionary.English.Keys.Order(StringComparer.Ordinal);

        // Assert
        Assert.Equal(dictionary.Russian.Keys.Order(StringComparer.Ordinal), translated);
    }

    /*
     * Этот тест проверяет, что константы содержат ключи словаря и каждая из них используется.
     * Константа с опечаткой в значении не ломает сборку: вместо текста на странице появился бы сам ключ.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [MemberData(nameof(Paths))]
    public void Code_UsesExactlyDictionaryKeys(string path)
    {
        // Arrange
        TextDictionary dictionary = TextDictionary.Open(path);

        // Act
        string[] used = dictionary.FindUsedKeys();

        // Assert
        Assert.Equal(dictionary.Russian.Keys.Order(StringComparer.Ordinal), used);
    }

    /*
     * Этот тест проверяет, что перевод подставляет те же значения, что и оригинал.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [MemberData(nameof(Paths))]
    public void Translation_HasSamePlaceholders(string path)
    {
        // Arrange
        TextDictionary dictionary = TextDictionary.Open(path);

        // Act
        IEnumerable<string> different = dictionary.English
            .Where(text => GetPlaceholders(text.Value) != GetPlaceholders(dictionary.Russian.GetValueOrDefault(text.Key, string.Empty)))
            .Select(text => text.Key);

        // Assert
        Assert.Empty(different);
    }

    /*
     * Этот тест проверяет, что английский текст не пуст и не остался русским.
     */
    [Theory(Timeout = TestTimeouts.UNIT)]
    [MemberData(nameof(Paths))]
    public void Translation_IsEnglish(string path)
    {
        // Arrange
        TextDictionary dictionary = TextDictionary.Open(path);

        // Act
        IEnumerable<string> untranslated = dictionary.English
            .Where(text => string.IsNullOrWhiteSpace(text.Value) || Regex.IsMatch(text.Value, @"\p{IsCyrillic}"))
            .Select(text => text.Key);

        // Assert
        Assert.Empty(untranslated);
    }

    /*
     * Этот тест проверяет, что код не передаёт словарю ключ строкой: такую опечатку не заметил бы компилятор.
     */
    [Fact(Timeout = TestTimeouts.UNIT)]
    public void Code_PassesKeysAsConstants()
    {
        // Act
        string[] files = TextDictionary.FindLiteralKeys();

        // Assert
        Assert.Empty(files);
    }

    private static string GetPlaceholders(string text)
    {
        return string.Join(' ', Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).Order(StringComparer.Ordinal));
    }
}
