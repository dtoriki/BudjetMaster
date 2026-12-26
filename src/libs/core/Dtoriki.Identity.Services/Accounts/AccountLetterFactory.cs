using System.Text;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Identity.Services.Resources;
using Dtoriki.Mail;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;

namespace Dtoriki.Identity.Services.Accounts;

// Текст письма создаётся на языке того, кто его запросил: в очередь попадает уже готовое письмо.
internal static class AccountLetterFactory
{
    public static MailLetter CreateConfirmation(
        IdentityUserEntity user,
        string token,
        AccountMailOptions options,
        IMailLayout layout,
        IStringLocalizer<IdentityTexts> localizer)
    {
        return Create(
            user,
            layout,
            options,
            new MailContent(
                Title: localizer[IdentityTexts.CONFIRMATION_LETTER_TITLE],
                Intro: localizer[IdentityTexts.CONFIRMATION_LETTER_INTRO, user.UserName ?? string.Empty, options.ProductName],
                Action: localizer[IdentityTexts.CONFIRMATION_LETTER_ACTION],
                Link: CreateLink(options, options.ConfirmEmailPath, user.Id, token),
                Outro: localizer[IdentityTexts.CONFIRMATION_LETTER_OUTRO]),
            AccountTokenLifetimes.EmailConfirmation);
    }

    public static MailLetter CreatePasswordReset(
        IdentityUserEntity user,
        string token,
        AccountMailOptions options,
        IMailLayout layout,
        IStringLocalizer<IdentityTexts> localizer)
    {
        return Create(
            user,
            layout,
            options,
            new MailContent(
                Title: localizer[IdentityTexts.RESET_LETTER_TITLE],
                Intro: localizer[IdentityTexts.RESET_LETTER_INTRO, user.UserName ?? string.Empty, options.ProductName],
                Action: localizer[IdentityTexts.RESET_LETTER_ACTION],
                Link: CreateLink(options, options.ResetPasswordPath, user.Id, token),
                Outro: localizer[IdentityTexts.RESET_LETTER_OUTRO]),
            AccountTokenLifetimes.PasswordReset);
    }

    // Код Identity содержит знаки «+» и «/», которые почтовые программы и браузеры могут исказить.
    public static string EncodeToken(string token)
    {
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    public static string? DecodeToken(string code)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string CreateLink(AccountMailOptions options, string path, Guid userId, string token)
    {
        return $"{options.BaseUrl.TrimEnd('/')}{path}?userId={userId}&code={EncodeToken(token)}";
    }

    private static MailLetter Create(
        IdentityUserEntity user,
        IMailLayout layout,
        AccountMailOptions options,
        MailContent content,
        TimeSpan lifetime)
    {
        return new MailLetter(
            user.Email!,
            Subject: $"{content.Title} — {options.ProductName}",
            TextBody: $"{content.Intro}\n\n{content.Action}:\n{content.Link}\n\n{content.Outro}\n",
            HtmlBody: layout.Render(content),
            lifetime);
    }
}
