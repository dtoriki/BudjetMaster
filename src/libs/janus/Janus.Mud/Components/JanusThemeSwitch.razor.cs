using Microsoft.AspNetCore.Components;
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
public partial class JanusThemeSwitch : ComponentBase
{
    private sealed record ThemeOption(JanusThemeMode Mode, string Name, string Label, string Icon);

    private static readonly ThemeOption[] _options =
    [
        new ThemeOption(JanusThemeMode.Light, "light", "Светлая тема", Icons.Material.Outlined.LightMode),
        new ThemeOption(JanusThemeMode.System, "system", "Тема системы", Icons.Material.Outlined.DesktopWindows),
        new ThemeOption(JanusThemeMode.Dark, "dark", "Тёмная тема", Icons.Material.Outlined.DarkMode),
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
