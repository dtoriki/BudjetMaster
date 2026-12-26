using System.Globalization;
using Janus.Budget.Contracts;

namespace Janus.Budget.Mud;

// Названия MCC на языке страницы и поиск по справочнику.
internal static class MccNames
{
    // Код, которого нет в справочнике, показан как есть.
    public static string GetName(IReadOnlyList<MccDetails> mccs, string code)
    {
        MccDetails? mcc = mccs.FirstOrDefault(mcc => mcc.Code == code);

        return mcc is null ? $"MCC {code}" : GetName(mcc);
    }

    // Подпись поля и строки списка. Недописанный код остаётся без названия.
    public static string GetLabel(IReadOnlyList<MccDetails> mccs, string? code)
    {
        MccDetails? mcc = mccs.FirstOrDefault(mcc => mcc.Code == code);

        return mcc is null ? code ?? string.Empty : $"{mcc.Code} · {GetName(mcc)}";
    }

    // Возвращает коды, которые начинаются с текста или содержат его в названии. Код не из справочника тоже можно выбрать.
    public static IEnumerable<string> Find(IReadOnlyList<MccDetails> mccs, string? text)
    {
        string query = text?.Trim() ?? string.Empty;
        if (query.Length == 0 || mccs.Any(mcc => GetLabel(mccs, mcc.Code) == query))
        {
            return mccs.Select(mcc => mcc.Code);
        }

        string[] codes = mccs
            .Where(mcc => mcc.Code.StartsWith(query, StringComparison.Ordinal)
                || GetName(mcc).Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .Select(mcc => mcc.Code)
            .ToArray();

        return codes.Length == 0 && MccCode.IsValid(query) ? [query] : codes;
    }

    private static string GetName(MccDetails mcc)
    {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? mcc.EnglishName : mcc.Name;
    }
}
