namespace Dtoriki.Identity.Services.Resources;

/// <summary>
/// Содержит ключи текстов и указывает службе <c>IStringLocalizer</c> словари с текстами библиотеки: <c>IdentityTexts.resx</c> на русском языке и <c>IdentityTexts.en.resx</c> на английском.
/// </summary>
public sealed class IdentityTexts
{
    internal const string SIGN_IN_REJECTED = "SignInRejected";
    internal const string SIGN_IN_EMPTY_CREDENTIALS = "SignInEmptyCredentials";
    internal const string SIGN_IN_CANCELLED = "SignInCancelled";
    internal const string SIGN_IN_FORBIDDEN = "SignInForbidden";
    internal const string SIGN_IN_TWO_FACTOR_REQUIRED = "SignInTwoFactorRequired";
    internal const string REGISTRATION_LIMIT_EXCEEDED = "RegistrationLimitExceeded";
    internal const string USER_NOT_FOUND = "UserNotFound";
    internal const string LINK_INVALID = "LinkInvalid";
    internal const string PASSWORD_NOT_CHANGED = "PasswordNotChanged";
    internal const string DEFAULT_ERROR = "DefaultError";
    internal const string CONCURRENCY_FAILURE = "ConcurrencyFailure";
    internal const string DUPLICATE_ACCOUNT = "DuplicateAccount";
    internal const string INVALID_USER_NAME = "InvalidUserName";
    internal const string INVALID_EMAIL = "InvalidEmail";
    internal const string PASSWORD_TOO_SHORT = "PasswordTooShort";
    internal const string PASSWORD_REQUIRES_UNIQUE_CHARS = "PasswordRequiresUniqueChars";
    internal const string PASSWORD_REQUIRES_NON_ALPHANUMERIC = "PasswordRequiresNonAlphanumeric";
    internal const string PASSWORD_REQUIRES_DIGIT = "PasswordRequiresDigit";
    internal const string PASSWORD_REQUIRES_LOWER = "PasswordRequiresLower";
    internal const string PASSWORD_REQUIRES_UPPER = "PasswordRequiresUpper";
    internal const string PASSWORD_MISMATCH = "PasswordMismatch";
    internal const string INVALID_TOKEN = "InvalidToken";
    internal const string CONFIRMATION_LETTER_TITLE = "ConfirmationLetterTitle";
    internal const string CONFIRMATION_LETTER_INTRO = "ConfirmationLetterIntro";
    internal const string CONFIRMATION_LETTER_ACTION = "ConfirmationLetterAction";
    internal const string CONFIRMATION_LETTER_OUTRO = "ConfirmationLetterOutro";
    internal const string RESET_LETTER_TITLE = "ResetLetterTitle";
    internal const string RESET_LETTER_INTRO = "ResetLetterIntro";
    internal const string RESET_LETTER_ACTION = "ResetLetterAction";
    internal const string RESET_LETTER_OUTRO = "ResetLetterOutro";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="IdentityTexts"/>.
    /// </summary>
    public IdentityTexts()
    {
    }
}
