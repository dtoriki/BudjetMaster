using System.Text;
using Dtoriki.Identity.Data.Entities;
using Dtoriki.Mail;
using Microsoft.AspNetCore.WebUtilities;

namespace Dtoriki.Identity.Services.Accounts;

internal static class AccountLetterFactory
{
    public static MailLetter CreateConfirmation(IdentityUserEntity user, string token, AccountMailOptions options, IMailLayout layout)
    {
        return Create(
            user,
            layout,
            options,
            new MailContent(
                Title: "Подтвердите адрес",
                Intro: $"Этот адрес указан в учётной записи {user.UserName} в {options.ProductName}. Подтвердите его, чтобы можно было восстановить пароль.",
                Action: "Подтвердить адрес",
                Link: CreateLink(options, options.ConfirmEmailPath, user.Id, token),
                Outro: "Ссылка действует 3 дня. Если вы не регистрировались, не открывайте её и удалите письмо."),
            AccountTokenLifetimes.EmailConfirmation);
    }

    public static MailLetter CreatePasswordReset(IdentityUserEntity user, string token, AccountMailOptions options, IMailLayout layout)
    {
        return Create(
            user,
            layout,
            options,
            new MailContent(
                Title: "Новый пароль",
                Intro: $"Для учётной записи {user.UserName} в {options.ProductName} запрошен новый пароль.",
                Action: "Задать новый пароль",
                Link: CreateLink(options, options.ResetPasswordPath, user.Id, token),
                Outro: "Ссылка действует 1 час и только один раз. Если вы не просили новый пароль, удалите письмо: старый продолжит работать."),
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
