namespace Dtoriki.Mail;

/// <summary>
/// Содержимое письма с одной ссылкой, не зависящее от оформления. Значения передаются без экранирования.
/// </summary>
/// <param name="Title">Заголовок.</param>
/// <param name="Intro">Текст перед ссылкой.</param>
/// <param name="Action">Надпись на кнопке.</param>
/// <param name="Link">Адрес, на который ведёт кнопка.</param>
/// <param name="Outro">Текст после ссылки.</param>
public sealed record MailContent(string Title, string Intro, string Action, string Link, string Outro);
