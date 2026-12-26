using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Janus.Resources.Tests;

// Словарь из исходного кода: пара файлов *.resx и *.en.resx и проект, который к нему обращается.
internal sealed class TextDictionary
{
    private const string TRANSLATION_SUFFIX = ".en.resx";

    private readonly string _path;

    public IReadOnlyDictionary<string, string> Russian => Read(_path);

    public IReadOnlyDictionary<string, string> English => Read(Path.ChangeExtension(_path, null) + TRANSLATION_SUFFIX);

    private TextDictionary(string path)
    {
        _path = path;
    }

    // Возвращает пути словарей от корня репозитория: новый словарь попадает в проверку сам.
    public static string[] FindAll()
    {
        string root = FindRoot();

        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.resx", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(TRANSLATION_SUFFIX, StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    public static TextDictionary Open(string path)
    {
        return new TextDictionary(Path.Combine(FindRoot(), path));
    }

    /*
     * Ключи, которые читает код: через константы класса словаря (Localizer[AuthTexts.LOGIN_LINK])
     * или через его свойства (GetText(nameof(Ключ))).
     */
    public string[] FindUsedKeys()
    {
        string name = Path.GetFileNameWithoutExtension(_path);
        string dictionaryCode = File.ReadAllText(Path.ChangeExtension(_path, ".cs"));
        Dictionary<string, string> constants = Regex.Matches(dictionaryCode, @"const string (?<name>\w+) = ""(?<key>\w+)""")
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["key"].Value);
        IEnumerable<string> propertyKeys = Regex.Matches(dictionaryCode, @"GetText\(nameof\((?<key>\w+)\)\)")
            .Select(match => match.Groups["key"].Value);

        return ReadSources()
            .SelectMany(source => Regex.Matches(source.Code, $@"\b{name}\.(?<name>\w+)"))
            .Select(match => constants.GetValueOrDefault(match.Groups["name"].Value))
            .OfType<string>()
            .Concat(propertyKeys)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    // Возвращает файлы, где ключ передан словарю строкой, а не константой.
    public static string[] FindLiteralKeys()
    {
        return ReadSources()
            .Where(source => Regex.IsMatch(source.Code, @"ocalizer\[\$?"""))
            .Select(source => source.Path)
            .ToArray();
    }

    private static IEnumerable<(string Path, string Code)> ReadSources()
    {
        return Directory.EnumerateFiles(Path.Combine(FindRoot(), "src"), "*.*", SearchOption.AllDirectories)
            .Where(path => Path.GetExtension(path) is ".cs" or ".razor" or ".cshtml")
            .Select(path => (path, File.ReadAllText(path)));
    }

    private static Dictionary<string, string> Read(string path)
    {
        return XDocument.Load(path).Root.Elements("data")
            .ToDictionary(data => data.Attribute("name").Value, data => data.Element("value").Value);
    }

    private static string FindRoot()
    {
        DirectoryInfo directory = new(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "Janus.slnx")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("Не найден корень репозитория.");
        }

        return directory.FullName;
    }
}
