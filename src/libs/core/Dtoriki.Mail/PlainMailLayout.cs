using System.Net;
using Dtoriki.Mail.Resources;
using Microsoft.Extensions.Localization;

namespace Dtoriki.Mail;

/// <summary>
/// Оформляет письма без фирменного стиля: тёмный текст и кнопка на белом фоне.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class PlainMailLayout : IMailLayout
{
    private readonly IStringLocalizer<MailTexts> _localizer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="PlainMailLayout"/>.
    /// </summary>
    /// <param name="localizer">Словарь общих текстов писем.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="localizer"/> равен <see langword="null"/>.</exception>
    public PlainMailLayout(IStringLocalizer<MailTexts> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        _localizer = localizer;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="content"/> равно <see langword="null"/>.</exception>
    public string Render(MailContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        string link = WebUtility.HtmlEncode(content.Link);

        return $"""
            <!DOCTYPE html>
            <html lang="{_localizer[MailTexts.LANGUAGE]}">
            <body style="margin:0;padding:24px;font:16px/1.5 Arial,sans-serif;color:#1c1c1c;background:#ffffff">
            <h1 style="font-size:22px">{WebUtility.HtmlEncode(content.Title)}</h1>
            <p>{WebUtility.HtmlEncode(content.Intro)}</p>
            <p><a href="{link}" style="display:inline-block;padding:14px 24px;color:#ffffff;background:#1c1c1c;text-decoration:none">{WebUtility.HtmlEncode(content.Action)}</a></p>
            <p>{WebUtility.HtmlEncode(content.Outro)}</p>
            <p style="font-size:13px;color:#5c5c5c;word-break:break-all">{WebUtility.HtmlEncode(_localizer[MailTexts.LINK_FALLBACK])}<br>{link}</p>
            </body>
            </html>
            """;
    }
}
