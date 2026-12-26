using System.Resources;

namespace Dtoriki.Mud.Authentication.Resources;

/*
 * Атрибуты проверки читают текст из статических свойств (ErrorMessageResourceType), а не из IStringLocalizer.
 * Свойство вычисляется при каждой проверке, поэтому текст соответствует языку страницы.
 */
internal static class ValidationTexts
{
    private static readonly ResourceManager _resources = new(typeof(ValidationTexts));

    public static string SignInNameRequired => GetText(nameof(SignInNameRequired));

    public static string UserNameRequired => GetText(nameof(UserNameRequired));

    public static string UserNameTooLong => GetText(nameof(UserNameTooLong));

    public static string EmailRequired => GetText(nameof(EmailRequired));

    public static string EmailInvalid => GetText(nameof(EmailInvalid));

    public static string EmailTooLong => GetText(nameof(EmailTooLong));

    public static string PasswordRequired => GetText(nameof(PasswordRequired));

    public static string PasswordTooLong => GetText(nameof(PasswordTooLong));

    public static string PasswordConfirmationRequired => GetText(nameof(PasswordConfirmationRequired));

    public static string PasswordConfirmationMismatch => GetText(nameof(PasswordConfirmationMismatch));

    private static string GetText(string name)
    {
        return _resources.GetString(name) ?? name;
    }
}
