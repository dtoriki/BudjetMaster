namespace Janus.Api.Auth.Resources;

/// <summary>
/// Содержит ключи текстов и указывает службе <c>IStringLocalizer</c> словари с ответами API: <c>ApiAuthTexts.resx</c> на русском языке и <c>ApiAuthTexts.en.resx</c> на английском.
/// </summary>
public sealed class ApiAuthTexts
{
    internal const string LETTER_LIMIT_EXCEEDED = "LetterLimitExceeded";
    internal const string LETTER_UNAVAILABLE = "LetterUnavailable";
    internal const string PASSWORD_LOCKED_OUT = "PasswordLockedOut";
    internal const string SELF_DELETION_FORBIDDEN = "SelfDeletionForbidden";
    internal const string SELF_BLOCK_FORBIDDEN = "SelfBlockForbidden";
    internal const string SELF_DEMOTION_FORBIDDEN = "SelfDemotionForbidden";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="ApiAuthTexts"/>.
    /// </summary>
    public ApiAuthTexts()
    {
    }
}
