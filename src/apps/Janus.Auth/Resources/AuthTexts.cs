namespace Janus.Auth.Resources;

/// <summary>
/// Содержит ключи текстов и указывает службе <c>IStringLocalizer</c> словари страниц: <c>AuthTexts.resx</c> на русском языке и <c>AuthTexts.en.resx</c> на английском.
/// </summary>
public sealed class AuthTexts
{
    internal const string NOT_FOUND = "NotFound";
    internal const string UNHANDLED_ERROR = "UnhandledError";
    internal const string RELOAD = "Reload";
    internal const string LOGIN_PAGE_TITLE = "LoginPageTitle";
    internal const string REGISTER_PAGE_TITLE = "RegisterPageTitle";
    internal const string FORGOT_PASSWORD_PAGE_TITLE = "ForgotPasswordPageTitle";
    internal const string RESET_PASSWORD_PAGE_TITLE = "ResetPasswordPageTitle";
    internal const string CONFIRM_EMAIL_PAGE_TITLE = "ConfirmEmailPageTitle";
    internal const string ERROR_PAGE_TITLE = "ErrorPageTitle";
    internal const string ACCESS_DENIED_TITLE = "AccessDeniedTitle";
    internal const string ACCESS_DENIED_TEXT = "AccessDeniedText";
    internal const string ERROR_TITLE = "ErrorTitle";
    internal const string ERROR_TEXT = "ErrorText";
    internal const string NO_ACCOUNT_QUESTION = "NoAccountQuestion";
    internal const string REGISTER_LINK = "RegisterLink";
    internal const string HAS_ACCOUNT_QUESTION = "HasAccountQuestion";
    internal const string REMEMBERED_PASSWORD_QUESTION = "RememberedPasswordQuestion";
    internal const string LOGIN_LINK = "LoginLink";
    internal const string GO_TO_LOGIN_LINK = "GoToLoginLink";
    internal const string OR = "Or";
    internal const string REQUEST_NEW_LINK = "RequestNewLink";
    internal const string PASSWORD_HINT = "PasswordHint";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="AuthTexts"/>.
    /// </summary>
    public AuthTexts()
    {
    }
}
