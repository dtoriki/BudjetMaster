using System.Net;
using Dtoriki.Mail;
using Dtoriki.Mail.Resources;
using Microsoft.Extensions.Localization;

namespace Janus.Mail.Layout;

/// <summary>
/// Оформляет письма в стиле страниц входа Janus: тёмный фон, круг из двух половин и коралловая кнопка.
/// </summary>
/// <exception cref="ArgumentNullException"/>
public sealed class JanusMailLayout : IMailLayout
{
    // Цвета повторяют тёмную тему страниц входа.
    private const string BACKGROUND = "#120c17";
    private const string SURFACE = "#21162b";
    private const string LINE = "#4a3758";
    private const string TEXT = "#fbf2f0";
    private const string TEXT_MUTED = "#b9a6c2";
    private const string ACTION_TEXT = "#220c0c";
    private const string INS = "#56e0b4";
    private const string OUTS = "#ff7b5f";
    private const string FONT = "font-family:Arial,Helvetica,sans-serif";
    private const string TABLE = "role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"";
    private const int FLOW_LINE_COUNT = 5;

    // Прозрачность поддерживают не все почтовые программы, поэтому затухание линий задано готовыми цветами.
    private static readonly string[] _insFlow = ["#1c2b2c", "#2f6b5d", INS];
    private static readonly string[] _outsFlow = [OUTS, "#7d403c", "#2f1a22"];

    /*
     * Рисунок собран из ячеек таблицы, а не из картинки: внешние изображения почтовые программы
     * часто блокируют, а SVG не показывают. Где скругления не поддерживаются, остаются два цветных прямоугольника.
     */
    private static readonly string _mark = $"""
        <table {TABLE} width="100%"><tr>
        <td valign="middle">{CreateFlow(_insFlow)}</td>
        <td width="41" height="82" bgcolor="#1f4f47" style="width:41px;height:82px;background-color:#1f4f47;border:3px solid {INS};border-radius:44px 0 0 44px;font-size:0;line-height:0">&nbsp;</td>
        <td width="8" style="width:8px;font-size:0;line-height:0">&nbsp;</td>
        <td width="41" height="82" bgcolor="#5c302f" style="width:41px;height:82px;background-color:#5c302f;border:3px solid {OUTS};border-radius:0 44px 44px 0;font-size:0;line-height:0">&nbsp;</td>
        <td valign="middle">{CreateFlow(_outsFlow)}</td>
        </tr></table>
        """;

    private readonly IStringLocalizer<MailTexts> _localizer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="JanusMailLayout"/>.
    /// </summary>
    /// <param name="localizer">Словарь общих текстов писем.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="localizer"/> равен <see langword="null"/>.</exception>
    public JanusMailLayout(IStringLocalizer<MailTexts> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        _localizer = localizer;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="content"/> равно <see langword="null"/>.</exception>
    public string Render(MailContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        string title = WebUtility.HtmlEncode(content.Title);
        string link = WebUtility.HtmlEncode(content.Link);

        return $"""
            <!DOCTYPE html>
            <html lang="{_localizer[MailTexts.LANGUAGE]}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta name="color-scheme" content="dark">
            <title>{title}</title>
            </head>
            <body bgcolor="{BACKGROUND}" style="margin:0;padding:0;background-color:{BACKGROUND}">
            <table {TABLE} width="100%" bgcolor="{BACKGROUND}" style="background-color:{BACKGROUND}"><tr><td align="center" style="padding:32px 12px">
            <!--[if mso]><table {TABLE} width="480"><tr><td><![endif]-->
            <table {TABLE} width="100%" style="max-width:480px;table-layout:fixed">
            <tr><td>
            {_mark}
            </td></tr>
            <tr><td align="center" style="padding:20px 0 24px;{FONT};color:{TEXT};font-size:34px;line-height:40px;font-weight:bold">Janus<br>
            <span style="font-size:18px;line-height:26px;color:{TEXT_MUTED}"><span style="color:{INS}">Ins</span> &amp; <span style="color:{OUTS}">Outs</span></span></td></tr>
            <tr><td bgcolor="{SURFACE}" style="padding:28px 24px;background-color:{SURFACE};border:1px solid {LINE};border-radius:20px;{FONT};color:{TEXT};font-size:16px;line-height:24px">
            <h1 style="margin:0 0 12px;font-size:22px;line-height:28px;color:{TEXT}">{title}</h1>
            <p style="margin:0 0 24px">{WebUtility.HtmlEncode(content.Intro)}</p>
            <table {TABLE} width="100%"><tr><td align="center" bgcolor="{OUTS}" style="background-color:{OUTS};border-radius:12px">
            <a href="{link}" style="display:block;padding:15px 12px;{FONT};font-size:16px;line-height:22px;font-weight:bold;color:{ACTION_TEXT};text-decoration:none">{WebUtility.HtmlEncode(content.Action)}</a>
            </td></tr></table>
            <p style="margin:24px 0 0;color:{TEXT_MUTED};font-size:14px;line-height:21px">{WebUtility.HtmlEncode(content.Outro)}</p>
            </td></tr>
            <tr><td style="padding:20px 24px 0;{FONT};color:{TEXT_MUTED};font-size:12px;line-height:18px;word-wrap:break-word">{WebUtility.HtmlEncode(_localizer[MailTexts.LINK_FALLBACK])}<br>
            <a href="{link}" style="color:{TEXT_MUTED};text-decoration:underline;word-break:break-all">{link}</a></td></tr>
            </table>
            <!--[if mso]></td></tr></table><![endif]-->
            </td></tr></table>
            </body>
            </html>
            """;
    }

    private static string CreateFlow(string[] colors)
    {
        string segments = string.Concat(colors.Select(
            color => $"<td height=\"2\" bgcolor=\"{color}\" style=\"height:2px;background-color:{color};font-size:0;line-height:0\">&nbsp;</td>"));
        string gap = $"<tr><td colspan=\"{colors.Length}\" height=\"12\" style=\"height:12px;font-size:0;line-height:0\">&nbsp;</td></tr>";
        string rows = string.Join(gap, Enumerable.Repeat($"<tr>{segments}</tr>", FLOW_LINE_COUNT));

        return $"<table {TABLE} width=\"100%\">{rows}</table>";
    }
}
