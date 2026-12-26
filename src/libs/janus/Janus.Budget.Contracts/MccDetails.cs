namespace Janus.Budget.Contracts;

/// <summary>
/// Запись справочника MCC: вид торговой точки.
/// </summary>
/// <param name="Code">Код из четырёх цифр.</param>
/// <param name="Name">Название на русском языке.</param>
/// <param name="EnglishName">Название на английском языке.</param>
public sealed record MccDetails(string Code, string Name, string EnglishName);
