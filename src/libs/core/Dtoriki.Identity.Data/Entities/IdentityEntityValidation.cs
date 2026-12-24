using System.Runtime.CompilerServices;

namespace Dtoriki.Identity.Data.Entities;

/*
 * Внутренние помощники валидации значений сущностей Identity.
 * Вынесены в отдельный тип, чтобы не дублировать однотипные проверки в семи сущностях.
 */
internal static class IdentityEntityValidation
{
    private const int MAX_EMAIL_LENGTH = 256;
    private const int MAX_PHONE_LENGTH = 32;
    private const int MIN_PHONE_DIGITS = 10;
    private const int MAX_PHONE_DIGITS = 15;

    internal static void ThrowIfWhiteSpace(string value, [CallerMemberName] string? memberName = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"Значение {memberName} не может быть пустым или состоять из пробелов.", memberName);
        }
    }

    internal static void ThrowIfTooLong(string value, int maxLength, [CallerMemberName] string? memberName = null)
    {
        if (value.Length > maxLength)
        {
            throw new ArgumentOutOfRangeException(memberName, $"Значение {memberName} превышает максимальную длину {maxLength}.");
        }
    }

    internal static void ThrowIfEmptyString(string? value, [CallerMemberName] string? memberName = null)
    {
        if (value is not null && value.Length == 0)
        {
            throw new ArgumentException($"Значение {memberName} не может быть пустой строкой.", memberName);
        }
    }

    /*
     * Нормализация email: усечение пробелов и приведение к верхнему регистру инвариантной культуры.
     * Формат проверяется минимально достаточным способом (одна '@', непустые локальная и доменная части,
     * домен содержит точку) — полная RFC-валидация делегируется ASP.NET Core Identity.
     */
    internal static string NormalizeEmail(string value, [CallerMemberName] string? memberName = null)
    {
        ThrowIfWhiteSpace(value, memberName);
        ThrowIfTooLong(value, MAX_EMAIL_LENGTH, memberName);

        string trimmed = value.Trim();
        int separatorIndex = trimmed.IndexOf('@', StringComparison.Ordinal);

        if (separatorIndex <= 0
            || separatorIndex != trimmed.LastIndexOf('@')
            || separatorIndex == trimmed.Length - 1
            || !trimmed.AsSpan(separatorIndex + 1).Contains('.'))
        {
            throw new FormatException($"Некорректный формат email в значении {memberName}.");
        }

        return trimmed.ToUpperInvariant();
    }

    internal static bool AreEmailsEquivalent(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
        {
            return false;
        }

        return string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /*
     * Валидация телефона: 10–15 значащих цифр, допустимые форматирующие символы,
     * '+' только в первой позиции, длина исходной строки не более 32 символов.
     */
    internal static void ValidatePhone(string value, [CallerMemberName] string? memberName = null)
    {
        ThrowIfWhiteSpace(value, memberName);
        ThrowIfTooLong(value, MAX_PHONE_LENGTH, memberName);

        int digits = value.Count(char.IsAsciiDigit);
        if (digits < MIN_PHONE_DIGITS || digits > MAX_PHONE_DIGITS)
        {
            throw new FormatException($"Значение {memberName} должно содержать от {MIN_PHONE_DIGITS} до {MAX_PHONE_DIGITS} цифр.");
        }

        int plusIndex = value.IndexOf('+', StringComparison.Ordinal);
        if (plusIndex > 0 || value.Count(symbol => symbol == '+') > 1)
        {
            throw new FormatException($"Символ '+' в значении {memberName} допустим только в первой позиции и только один раз.");
        }

        if (value.Any(symbol => !char.IsAsciiDigit(symbol) && symbol is not ('+' or '-' or ' ' or '(' or ')')))
        {
            throw new FormatException($"Значение {memberName} содержит недопустимые символы.");
        }
    }

    internal static bool ArePhonesEquivalent(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
        {
            return false;
        }

        return string.Equals(
            string.Concat(left.Where(char.IsAsciiDigit)),
            string.Concat(right.Where(char.IsAsciiDigit)),
            StringComparison.Ordinal);
    }
}
