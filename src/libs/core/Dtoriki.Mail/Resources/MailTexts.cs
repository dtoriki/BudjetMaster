namespace Dtoriki.Mail.Resources;

/// <summary>
/// Содержит ключи текстов и указывает службе <c>IStringLocalizer</c> словари с общими текстами писем: <c>MailTexts.resx</c> на русском языке и <c>MailTexts.en.resx</c> на английском.
/// </summary>
public sealed class MailTexts
{
    /// <summary>
    /// Ключ имени языка для атрибута <c>lang</c>.
    /// </summary>
    public const string LANGUAGE = "Language";

    /// <summary>
    /// Ключ пояснения к ссылке на случай, если кнопка не работает.
    /// </summary>
    public const string LINK_FALLBACK = "LinkFallback";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="MailTexts"/>.
    /// </summary>
    public MailTexts()
    {
    }
}
