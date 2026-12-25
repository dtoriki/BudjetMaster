using Janus.Mud.Components;
using Microsoft.AspNetCore.Components;

namespace Janus.Mud.Tests;

// Отдаёт тесту поставщик темы, внутри которого размещён.
internal sealed class ThemeProbe : ComponentBase
{
    [CascadingParameter]
    private JanusThemeProvider? ThemeProvider { get; set; }

    [Parameter]
    public Action<JanusThemeProvider?>? Captured { get; set; }

    // Возвращает содержимое поставщика: пробник и, если нужен, переключатель темы.
    public static RenderFragment CreateContent(Action<JanusThemeProvider?> captured, bool withSwitch = false)
    {
        return builder =>
        {
            builder.OpenComponent<ThemeProbe>(0);
            builder.AddComponentParameter(1, nameof(Captured), captured);
            builder.CloseComponent();

            if (withSwitch)
            {
                builder.OpenComponent<JanusThemeSwitch>(2);
                builder.CloseComponent();
            }
        };
    }

    protected override void OnParametersSet()
    {
        Captured?.Invoke(ThemeProvider);
    }
}
