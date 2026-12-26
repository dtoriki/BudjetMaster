using System.Globalization;

namespace Dtoriki.Blazor.Localization;

/// <summary>
/// Параметры смены языка страниц.
/// </summary>
public sealed class BlazorLocalizationOptions
{
    /// <summary>
    /// Возвращает или задаёт языки, доступные для выбора.
    /// </summary>
    public IReadOnlyList<CultureInfo> Languages { get; set; } = [];
}
