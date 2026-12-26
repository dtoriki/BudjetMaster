using Dtoriki.Blazor.Localization;
using Janus.Mud.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using MudBlazor;

namespace Janus.Mud.Components;

/// <summary>
/// Переключатель светлой, системной и тёмной темы.
/// </summary>
/// <remarks>
/// Работает внутри <see cref="JanusThemeProvider"/>; без него нажатия ничего не меняют.
/// </remarks>
/// <exception cref="JSException"/>
public partial class JanusThemeSwitch : LocalizedComponentBase<JanusMudTexts>
{
    private sealed record ThemeOption(JanusThemeMode Mode, string Name, Func<IStringLocalizer, LocalizedString> ReadLabel, string Icon);

    private static readonly ThemeOption[] _options =
    [
        new ThemeOption(JanusThemeMode.Light, "light", localizer => localizer[JanusMudTexts.THEME_LIGHT], Icons.Material.Outlined.LightMode),
        new ThemeOption(JanusThemeMode.System, "system", localizer => localizer[JanusMudTexts.THEME_SYSTEM], Icons.Material.Outlined.DesktopWindows),
        new ThemeOption(JanusThemeMode.Dark, "dark", localizer => localizer[JanusMudTexts.THEME_DARK], Icons.Material.Outlined.DarkMode),
    ];

    /// <summary>
    /// Возвращает или задаёт поставщик темы, в котором размещён переключатель.
    /// </summary>
    [CascadingParameter]
    private JanusThemeProvider? ThemeProvider { get; set; }

    /// <summary>
    /// Возвращает или задаёт дополнительные CSS-классы.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    private async Task SelectAsync(JanusThemeMode mode)
    {
        if (ThemeProvider is not null)
        {
            await ThemeProvider.SetModeAsync(mode);
        }
    }
}
