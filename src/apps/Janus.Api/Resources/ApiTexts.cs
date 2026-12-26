namespace Janus.Api.Resources;

/// <summary>
/// Содержит ключи текстов и указывает службе <c>IStringLocalizer</c> словари с ответами API: <c>ApiTexts.resx</c> на русском языке и <c>ApiTexts.en.resx</c> на английском.
/// </summary>
public sealed class ApiTexts
{
    internal const string ACCOUNT_NAME_REQUIRED = "AccountNameRequired";
    internal const string ACCOUNT_NOT_FOUND = "AccountNotFound";
    internal const string ACCOUNT_HAS_OPERATIONS = "AccountHasOperations";
    internal const string AMOUNT_INVALID = "AmountInvalid";
    internal const string DATE_REQUIRED = "DateRequired";
    internal const string CATEGORY_KIND_INVALID = "CategoryKindInvalid";
    internal const string CATEGORY_NAME_REQUIRED = "CategoryNameRequired";
    internal const string CATEGORY_EXISTS = "CategoryExists";
    internal const string MCC_INVALID = "MccInvalid";
    internal const string TARGET_ACCOUNT_INVALID = "TargetAccountInvalid";
    internal const string PERIOD_INVALID = "PeriodInvalid";

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="ApiTexts"/>.
    /// </summary>
    public ApiTexts()
    {
    }
}
