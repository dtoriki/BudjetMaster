namespace Dtoriki.Mail;

/// <summary>
/// Определяет контракт оформления писем.
/// </summary>
public interface IMailLayout
{
    /// <summary>
    /// Создаёт разметку HTML письма. Значения из <paramref name="content"/> в ней экранированы.
    /// </summary>
    /// <param name="content">Содержимое письма.</param>
    /// <returns>Документ HTML.</returns>
    string Render(MailContent content);
}
