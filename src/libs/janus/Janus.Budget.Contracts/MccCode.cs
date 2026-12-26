namespace Janus.Budget.Contracts;

/// <summary>
/// Код вида торговой точки (MCC): четыре цифры, которые присваивает банк.
/// </summary>
public static class MccCode
{
    /// <summary>
    /// Число цифр в коде.
    /// </summary>
    public const int LENGTH = 4;

    /// <summary>
    /// Проверяет, что строка состоит ровно из четырёх цифр.
    /// </summary>
    /// <param name="value">Проверяемая строка.</param>
    /// <returns><see langword="true"/>, если строка — код MCC, иначе <see langword="false"/>.</returns>
    public static bool IsValid(string? value)
    {
        return value?.Length == LENGTH && value.All(char.IsAsciiDigit);
    }
}
