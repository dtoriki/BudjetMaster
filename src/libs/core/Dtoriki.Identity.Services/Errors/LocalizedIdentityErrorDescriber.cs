using Dtoriki.Identity.Services.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace Dtoriki.Identity.Services.Errors;

/// <summary>
/// Описывает на языке текущей культуры ошибки ASP.NET Core Identity, которые возникают при регистрации и изменении профиля.
/// </summary>
/// <remarks>
/// Для занятого имени и занятого адреса электронной почты текст одинаков: он не сообщает,
/// какое именно из значений уже принадлежит другой учётной записи.
/// </remarks>
/// <exception cref="ArgumentNullException"/>
public sealed class LocalizedIdentityErrorDescriber : IdentityErrorDescriber
{
    private readonly IStringLocalizer<IdentityTexts> _localizer;

    /// <summary>
    /// Инициализирует новый экземпляр класса <see cref="LocalizedIdentityErrorDescriber"/>.
    /// </summary>
    /// <param name="localizer">Словарь текстов.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="localizer"/> равен <see langword="null"/>.</exception>
    public LocalizedIdentityErrorDescriber(IStringLocalizer<IdentityTexts> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        _localizer = localizer;
    }

    /// <inheritdoc/>
    public override IdentityError DefaultError()
    {
        return new LocalizedIdentityError(nameof(DefaultError), () => _localizer[IdentityTexts.DEFAULT_ERROR]);
    }

    /// <inheritdoc/>
    public override IdentityError ConcurrencyFailure()
    {
        return new LocalizedIdentityError(nameof(ConcurrencyFailure), () => _localizer[IdentityTexts.CONCURRENCY_FAILURE]);
    }

    /// <inheritdoc/>
    public override IdentityError DuplicateUserName(string userName)
    {
        return new LocalizedIdentityError(nameof(DuplicateUserName), () => _localizer[IdentityTexts.DUPLICATE_ACCOUNT]);
    }

    /// <inheritdoc/>
    public override IdentityError DuplicateEmail(string email)
    {
        return new LocalizedIdentityError(nameof(DuplicateEmail), () => _localizer[IdentityTexts.DUPLICATE_ACCOUNT]);
    }

    /// <inheritdoc/>
    public override IdentityError InvalidUserName(string? userName)
    {
        return new LocalizedIdentityError(nameof(InvalidUserName), () => _localizer[IdentityTexts.INVALID_USER_NAME]);
    }

    /// <inheritdoc/>
    public override IdentityError InvalidEmail(string? email)
    {
        return new LocalizedIdentityError(nameof(InvalidEmail), () => _localizer[IdentityTexts.INVALID_EMAIL]);
    }

    /// <inheritdoc/>
    public override IdentityError PasswordTooShort(int length)
    {
        return new LocalizedIdentityError(nameof(PasswordTooShort), () => _localizer[IdentityTexts.PASSWORD_TOO_SHORT, length]);
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
    {
        return new LocalizedIdentityError(nameof(PasswordRequiresUniqueChars), () => _localizer[IdentityTexts.PASSWORD_REQUIRES_UNIQUE_CHARS, uniqueChars]);
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresNonAlphanumeric()
    {
        return new LocalizedIdentityError(nameof(PasswordRequiresNonAlphanumeric), () => _localizer[IdentityTexts.PASSWORD_REQUIRES_NON_ALPHANUMERIC]);
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresDigit()
    {
        return new LocalizedIdentityError(nameof(PasswordRequiresDigit), () => _localizer[IdentityTexts.PASSWORD_REQUIRES_DIGIT]);
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresLower()
    {
        return new LocalizedIdentityError(nameof(PasswordRequiresLower), () => _localizer[IdentityTexts.PASSWORD_REQUIRES_LOWER]);
    }

    /// <inheritdoc/>
    public override IdentityError PasswordRequiresUpper()
    {
        return new LocalizedIdentityError(nameof(PasswordRequiresUpper), () => _localizer[IdentityTexts.PASSWORD_REQUIRES_UPPER]);
    }

    /// <inheritdoc/>
    public override IdentityError PasswordMismatch()
    {
        return new LocalizedIdentityError(nameof(PasswordMismatch), () => _localizer[IdentityTexts.PASSWORD_MISMATCH]);
    }

    /// <inheritdoc/>
    public override IdentityError InvalidToken()
    {
        return new LocalizedIdentityError(nameof(InvalidToken), () => _localizer[IdentityTexts.INVALID_TOKEN]);
    }
}
