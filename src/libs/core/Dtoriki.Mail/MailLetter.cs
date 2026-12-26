namespace Dtoriki.Mail;

/// <summary>
/// Письмо одному получателю.
/// </summary>
/// <param name="To">Адрес получателя.</param>
/// <param name="Subject">Тема.</param>
/// <param name="TextBody">Текст для почтовых программ, которые не показывают HTML.</param>
/// <param name="HtmlBody">Разметка HTML. Подставленные в неё значения должны быть уже экранированы.</param>
/// <param name="Lifetime">Срок, после которого письмо бесполезно и не отправляется, либо <see langword="null"/>, если срока нет.</param>
public sealed record MailLetter(string To, string Subject, string TextBody, string HtmlBody, TimeSpan? Lifetime = null);
