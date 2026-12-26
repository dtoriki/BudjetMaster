using System.Globalization;
using Dtoriki.Blazor.Localization;
using Dtoriki.Blazor.Localization.Components;
using Janus.Mud.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;

namespace Janus.Mud.Components;

/// <summary>
/// Переключатель языка страницы.
/// </summary>
/// <remarks>
/// Работает внутри <see cref="LanguageProvider"/> и показывает языки из
/// <see cref="BlazorLocalizationOptions.Languages"/>.
/// </remarks>
public partial class JanusLanguageSwitch : LocalizedComponentBase<JanusMudTexts>
{
    private IReadOnlyList<CultureInfo> Languages => Options.Value.Languages;

    /// <summary>
    /// Возвращает или задаёт параметры, которые содержат доступные языки.
    /// </summary>
    [Inject]
    private IOptions<BlazorLocalizationOptions> Options { get; set; } = default!;

    /// <summary>
    /// Возвращает или задаёт дополнительные CSS-классы.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    // Название языка пишется на нём самом, чтобы его узнал тот, кто не понимает текущий язык страницы.
    private static string GetName(CultureInfo language)
    {
        return language.TextInfo.ToTitleCase(language.NativeName);
    }
}
