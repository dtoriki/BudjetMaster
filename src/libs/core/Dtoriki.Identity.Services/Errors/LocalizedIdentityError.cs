using Dtoriki.Identity.Services.Results;
using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Errors;

/*
 * Description заполняется сразу, на языке запроса. Text читается при каждом обращении:
 * страница может сменить язык, когда ошибка уже показана.
 */
internal sealed class LocalizedIdentityError : IdentityError
{
    private readonly Func<string> _readText;

    public string Text => _readText();

    public LocalizedIdentityError(string code, Func<string> readText)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(readText);

        _readText = readText;
        Code = code;
        Description = readText();
    }

    public static string GetText(IdentityError error)
    {
        return error is LocalizedIdentityError localized ? localized.Text : error.Description;
    }

    public static OperationResult<TSuccess> CreateFailure<TSuccess>(IdentityResult result)
        where TSuccess : class
    {
        return OperationResult<TSuccess>.Failure(() => result.Errors.Select(GetText).ToArray());
    }
}
