namespace Janus.Mud.Resources;

/// <summary>
/// Содержит ключи текстов и указывает службе <c>IStringLocalizer</c> словари компонентов: <c>JanusMudTexts.resx</c> на русском языке и <c>JanusMudTexts.en.resx</c> на английском.
/// </summary>
public sealed class JanusMudTexts
{
    internal const string THEME_GROUP = "ThemeGroup";
    internal const string THEME_LIGHT = "ThemeLight";
    internal const string THEME_SYSTEM = "ThemeSystem";
    internal const string THEME_DARK = "ThemeDark";
    internal const string LANGUAGE_GROUP = "LanguageGroup";
    internal const string FLOW_DESCRIPTION = "FlowDescription";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusMudTexts"/>.
    /// </summary>
    public JanusMudTexts()
    {
    }
}
