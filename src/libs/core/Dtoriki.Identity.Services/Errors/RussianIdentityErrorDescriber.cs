using Microsoft.AspNetCore.Identity;

namespace Dtoriki.Identity.Services.Errors;

/// <summary>
/// Описывает на русском языке ошибки ASP.NET Core Identity, которые возникают при регистрации и изменении профиля.
/// </summary>
/// <remarks>
/// Для занятого имени и занятого адреса электронной почты текст одинаков: он не сообщает,
/// какое именно из значений уже принадлежит другой учётной записи.
/// </remarks>
public sealed class RussianIdentityErrorDescriber : IdentityErrorDescriber
{
    private const string DUPLICATE_ACCOUNT_DESCRIPTION = "Имя пользователя или адрес электронной почты уже используются.";

    /// <inheritdoc/>
    public override IdentityError DefaultError()
    {
        return Create(nameof(DefaultError), "Не удалось выполнить операцию. Повторите попытку позже.");
    }

    /// <inheritdoc/>
    public override IdentityError ConcurrencyFailure()
    {
        return Create(nameof(ConcurrencyFailure), "Данные уже изменены другим запросом. Повторите попытку.");
    }

    /// <inheritdoc/>
    public override IdentityError DuplicateUserName(string userName)
    {
        return Create(nameof(DuplicateUserName), DUPLICATE_ACCOUNT_DESCRIPTION);
    }

    /// <inheritdoc/>
    public override IdentityError DuplicateEmail(string email)
    {
        return Create(nameof(DuplicateEmail), DUPLICATE_ACCOUNT_DESCRIPTION);
    }

    /// <inheritdoc/>
    public override IdentityError InvalidUserName(string? userName)
    {
        return Create(nameof(InvalidUserName), "Имя пользователя может содержать только латинские буквы, цифры и знаки «-», «.», «_», «+».");
    }

    /// <inheritdoc/>
    public override IdentityError InvalidEmail(string? email)
    {
        return Create(nameof(InvalidEmail), "Адрес электронной почты указан неверно.");
    }

    /// <inheritdoc/>
    public override IdentityError PasswordTooShort(int length)
    {
        return Create(nameof(PasswordTooShort), $"Минимальная длина пароля — {length}.");
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
    {
        return Create(nameof(PasswordRequiresUniqueChars), $"Минимальное число разных символов в пароле — {uniqueChars}.");
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresNonAlphanumeric()
    {
        return Create(nameof(PasswordRequiresNonAlphanumeric), "Пароль должен содержать хотя бы один знак, кроме букв и цифр.");
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresDigit()
    {
        return Create(nameof(PasswordRequiresDigit), "Пароль должен содержать хотя бы одну цифру.");
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresLower()
    {
        return Create(nameof(PasswordRequiresLower), "Пароль должен содержать хотя бы одну строчную латинскую букву.");
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresUpper()
    {
        return Create(nameof(PasswordRequiresUpper), "Пароль должен содержать хотя бы одну заглавную латинскую букву.");
    }

    /// <inheritdoc/>
    public override IdentityError PasswordMismatch()
    {
        return Create(nameof(PasswordMismatch), "Текущий пароль указан неверно.");
    }

    /// <inheritdoc/>
    public override IdentityError InvalidToken()
    {
        return Create(nameof(InvalidToken), "Код недействителен или устарел.");
    }

    private static IdentityError Create(string code, string description)
    {
        return new IdentityError
        {
            Code = code,
            Description = description,
        };
    }
}
